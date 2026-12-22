using System.Collections.Concurrent;

namespace Net.Code.Graph.Core;

/// <summary>PageRank, closeness and betweenness on a <see cref="Topology{TVertex, TEdge}"/>.</summary>
/// <remarks>
/// Every floating-point sum is formed from the same terms in the same order whether the work runs on one thread or
/// many, so parallel results are bit-for-bit equal to sequential ones and independent of the number of threads.
/// </remarks>
internal static class RankingCore
{
    /// <summary>
    /// Vertex count from which <see cref="Centrality"/> runs its per-source searches in parallel, on a machine with
    /// more than one processor. Measured with <c>CentralityThresholdBenchmarks</c>; see docs/PERFORMANCE.md.
    /// </summary>
    public const int CentralityParallelThreshold = 64;

    /// <summary>
    /// Adjacency size (vertices plus edges) from which <see cref="PageRank"/> splits each iteration over the
    /// processors. Measured with <c>PageRankThresholdBenchmarks</c>; see docs/PERFORMANCE.md.
    /// </summary>
    public const int PageRankParallelThreshold = 40_000;

    /// <summary>Targets per parallel work item when gathering PageRank or folding betweenness.</summary>
    private const int RangeSize = 4096;

    /// <summary>Upper bound on the doubles held by one batch of per-source dependency rows (8 MB).</summary>
    private const int BatchCells = 1 << 20;

    /// <summary>
    /// Power iteration. Each vertex gathers its in-neighbors' shares in ascending source id order, which is the order
    /// in which a scatter over sources adds them, so gathering can run in parallel without changing any sum.
    /// </summary>
    /// <returns>The scores by vertex id, the number of iterations run, and whether the L1 change fell to the tolerance.</returns>
    public static (double[] Rank, int IterationCount, bool Converged) PageRank<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        double damping,
        int maxIterations,
        double tolerance,
        bool parallel,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;

        // In-adjacency ordered by source id: walk sources in id order and append each to its targets.
        var inOffsets = new int[n + 1];
        for (var slot = 0; slot < offsets[n]; slot++)
        {
            inOffsets[neighbors[slot] + 1]++;
        }

        for (var v = 0; v < n; v++)
        {
            inOffsets[v + 1] += inOffsets[v];
        }

        var inSources = new int[offsets[n]];
        var fill = inOffsets.AsSpan(0, n).ToArray();
        for (var source = 0; source < n; source++)
        {
            for (var slot = offsets[source]; slot < offsets[source + 1]; slot++)
            {
                inSources[fill[neighbors[slot]]++] = source;
            }
        }

        var rank = new double[n];
        Array.Fill(rank, 1d / n);
        var next = new double[n];
        var share = new double[n];
        var change = new double[(n + RangeSize - 1) / RangeSize];
        var sinks = new List<int>();
        for (var v = 0; v < n; v++)
        {
            if (offsets[v] == offsets[v + 1])
            {
                sinks.Add(v);
            }
        }

        var options = new ParallelOptions { CancellationToken = cancellationToken };
        var teleport = (1d - damping) / n;

        for (var iteration = 1; iteration <= maxIterations; iteration++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sinkSum = 0d;
            foreach (var sink in sinks)
            {
                sinkSum += rank[sink];
            }

            var sinkShare = (damping * sinkSum) / n;
            ForRanges(Share);
            ForRanges(range => Gather(range, sinkShare));

            // Added range by range, on one thread too, so that the sum is the same on any number of threads.
            var delta = 0d;
            foreach (var part in change)
            {
                delta += part;
            }

            (rank, next) = (next, rank);
            if (delta <= tolerance)
            {
                return (rank, iteration, true);
            }
        }

        return (rank, maxIterations, false);

        void ForRanges(Action<int> pass)
        {
            if (parallel)
            {
                Parallel.For(0, change.Length, options, pass);
                return;
            }

            for (var range = 0; range < change.Length; range++)
            {
                pass(range);
            }
        }

        // What each source gives to every one of its targets; the value of a vertex without targets is never read.
        void Share(int range)
        {
            var to = Math.Min(n, (range + 1) * RangeSize);
            for (var source = range * RangeSize; source < to; source++)
            {
                share[source] = (damping * rank[source]) / (offsets[source + 1] - offsets[source]);
            }
        }

        void Gather(int range, double sinkShare)
        {
            var difference = 0d;
            var to = Math.Min(n, (range + 1) * RangeSize);
            for (var target = range * RangeSize; target < to; target++)
            {
                var value = teleport;
                for (var slot = inOffsets[target]; slot < inOffsets[target + 1]; slot++)
                {
                    value += share[inSources[slot]];
                }

                if (sinkShare != 0d)
                {
                    value += sinkShare;
                }

                next[target] = value;
                difference += Math.Abs(value - rank[target]);
            }

            change[range] = difference;
        }
    }

    /// <summary>
    /// Closeness and betweenness from one breadth-first search per source (Brandes' algorithm).
    /// </summary>
    /// <remarks>
    /// Closeness of a source depends only on its own search. Betweenness adds every source's dependency to each vertex,
    /// in source id order: sources are processed in batches whose searches may run in parallel, each into its own row,
    /// and the rows are then added to the totals in source order (in parallel over vertices, never over sources), so
    /// each total receives the same terms in the same order as in a sequential run.
    /// </remarks>
    /// <returns>Closeness and betweenness by vertex id; betweenness of an undirected topology counts each pair once.</returns>
    public static (double[] Closeness, double[] Betweenness) Centrality<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        bool parallel,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var closeness = new double[n];
        var betweenness = new double[n];
        if (n == 0)
        {
            return (closeness, betweenness);
        }

        // Predecessors of a vertex are found among its in-neighbors; in an undirected topology those are its neighbors.
        var incoming = topology.IsUndirected ? topology.BothWays : topology.Reverse;

        // The batch size only bounds memory and keeps the processors busy; it never changes the result.
        var batch = parallel ? Math.Clamp(Math.Min(BatchCells / n, 16 * Environment.ProcessorCount), 1, n) : 1;
        var rows = new double[batch * n];
        var options = new ParallelOptions { CancellationToken = cancellationToken };
        var scratch = new ConcurrentBag<BreadthFirstScratch>();

        for (var first = 0; first < n; first += batch)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var count = Math.Min(batch, n - first);
            var start = first;
            if (parallel)
            {
                Parallel.For(0, count, options, i => Accumulate(start + i, rows.AsSpan(i * n, n)));
                Parallel.ForEach(Partitioner.Create(0, n, RangeSize), options, range => Fold(start, count, range.Item1, range.Item2));
            }
            else
            {
                Accumulate(start, rows.AsSpan(0, n));
                Fold(start, 1, 0, n);
            }
        }

        if (topology.IsUndirected)
        {
            for (var v = 0; v < n; v++)
            {
                betweenness[v] /= 2d;
            }
        }

        return (closeness, betweenness);

        void Accumulate(int source, Span<double> dependency)
        {
            if (!scratch.TryTake(out var state))
            {
                state = new BreadthFirstScratch(n);
            }

            closeness[source] = state.Run(topology, incoming, source, dependency);
            scratch.Add(state);
        }

        void Fold(int firstSource, int sourceCount, int from, int to)
        {
            for (var i = 0; i < sourceCount; i++)
            {
                var source = firstSource + i;
                var row = rows.AsSpan(i * n, n);
                for (var v = from; v < to; v++)
                {
                    if (v != source)
                    {
                        betweenness[v] += row[v];
                    }
                }
            }
        }
    }

    /// <summary>Reusable state of one Brandes search.</summary>
    private sealed class BreadthFirstScratch(int vertexCount)
    {
        private readonly int[] _distance = new int[vertexCount];
        private readonly double[] _paths = new double[vertexCount];
        private readonly int[] _order = new int[vertexCount];

        /// <summary>
        /// Counts shortest paths from <paramref name="source"/> breadth-first, then pushes dependencies back in
        /// reverse visiting order into <paramref name="dependency"/>, which it clears first.
        /// </summary>
        /// <returns>The closeness of <paramref name="source"/>.</returns>
        public double Run<TVertex, TEdge>(
            Topology<TVertex, TEdge> topology,
            Topology<TVertex, TEdge>.ReverseAdjacency incoming,
            int source,
            Span<double> dependency)
            where TVertex : notnull
            where TEdge : IEdge<TVertex>
        {
            var n = topology.VertexCount;
            var offsets = topology.Offsets;
            var neighbors = topology.Neighbors;
            var distance = _distance;
            var paths = _paths;
            var order = _order;
            distance.AsSpan().Fill(-1);
            Array.Clear(paths);
            dependency.Clear();

            paths[source] = 1d;
            distance[source] = 0;
            order[0] = source;
            int head = 0, tail = 1;
            var distanceSum = 0d;
            while (head < tail)
            {
                var u = order[head++];
                for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
                {
                    var w = neighbors[slot];
                    if (distance[w] < 0)
                    {
                        order[tail++] = w;
                        distance[w] = distance[u] + 1;
                        distanceSum += distance[w];
                    }

                    if (distance[w] == distance[u] + 1)
                    {
                        paths[w] += paths[u];
                    }
                }
            }

            var inOffsets = incoming.Offsets;
            var inNeighbors = incoming.Neighbors;
            for (var k = tail - 1; k > 0; k--)
            {
                var w = order[k];
                var push = 1d + dependency[w];
                for (var slot = inOffsets[w]; slot < inOffsets[w + 1]; slot++)
                {
                    var v = inNeighbors[slot];
                    if (distance[v] >= 0 && distance[v] == distance[w] - 1)
                    {
                        dependency[v] += (paths[v] / paths[w]) * push;
                    }
                }
            }

            var reached = tail - 1;
            return reached > 0 && distanceSum > 0d
                ? ((double)reached / Math.Max(1, n - 1)) * (reached / distanceSum)
                : 0d;
        }
    }
}
