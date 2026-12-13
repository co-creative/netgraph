using System.Numerics;
using System.Runtime.CompilerServices;
using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.Core;

/// <summary>Edge weights by edge id. Implemented by structs so the JIT specializes each search loop.</summary>
internal interface IEdgeWeights<TCost>
{
    TCost this[int edge] { get; }
}

/// <summary>Weights computed on demand by a caller-supplied selector.</summary>
internal readonly struct SelectorWeights<TEdge, TCost>(TEdge[] edges, Func<TEdge, TCost> selector) : IEdgeWeights<TCost>
{
    public TCost this[int edge]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => selector(edges[edge]);
    }
}

/// <summary>Weights stored in an array indexed by edge id.</summary>
internal readonly struct ArrayWeights<TCost>(TCost[] weights) : IEdgeWeights<TCost>
{
    public TCost this[int edge]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => weights[edge];
    }
}

/// <summary>Id-based shortest-path engines over a <see cref="Topology{TVertex, TEdge}"/>.</summary>
internal static class ShortestPathCore
{
    public const string WeightParameter = "weight";
    public const string HeuristicParameter = "heuristic";

    /// <summary>Raw output of a single-source search.</summary>
    internal readonly record struct Tree<TCost>(TCost[] Cost, int[] ParentEdge, bool[] Final, int[] SettleOrder, int SettledCount, int Found);

    /// <summary>
    /// Dijkstra's algorithm, or A* when <paramref name="heuristic"/> is given. Stops when <paramref name="target"/>
    /// (an id, or -1 for none) is settled. Ties are settled in discovery order.
    /// </summary>
    public static Tree<TCost> Dijkstra<TVertex, TEdge, TCost, TWeights>(
        Topology<TVertex, TEdge> topology,
        int source,
        TWeights weights,
        int target,
        Func<TVertex, TCost>? heuristic)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
        where TWeights : struct, IEdgeWeights<TCost>
    {
        var n = topology.VertexCount;
        var cost = new TCost[n];
        var parentEdge = new int[n];
        var seen = new bool[n];
        var final = new bool[n];
        var order = new int[n];
        var settled = 0;
        parentEdge.AsSpan().Fill(-1);

        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var edgeIds = topology.EdgeIds;
        var vertices = topology.Vertices;

        var heap = new MinHeap<TCost>(Math.Min(n, 1024));
        seen[source] = true;
        heap.Push(source, heuristic is null ? TCost.Zero : Heuristic(heuristic, vertices[source]));

        var found = -1;
        while (heap.TryPop(out var u, out _))
        {
            if (final[u])
            {
                continue;
            }

            final[u] = true;
            order[settled++] = u;
            if (u == target)
            {
                found = u;
                break;
            }

            var costU = cost[u];
            for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
            {
                var edge = edgeIds[slot];
                var weight = weights[edge];
                RequireNonNegative(weight);

                var v = neighbors[slot];
                if (final[v])
                {
                    continue;
                }

                var candidate = checked(costU + weight);
                if (seen[v] && candidate >= cost[v])
                {
                    continue;
                }

                seen[v] = true;
                cost[v] = candidate;
                parentEdge[v] = edge;
                heap.Push(v, heuristic is null ? candidate : checked(candidate + Heuristic(heuristic, vertices[v])));
            }
        }

        return new Tree<TCost>(cost, parentEdge, final, order, settled, found);
    }

    /// <summary>Unweighted shortest paths (each edge costs 1). Stops as soon as <paramref name="target"/> is discovered.</summary>
    public static Tree<int> BreadthFirst<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int source, int target)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var cost = new int[n];
        var parentEdge = new int[n];
        var seen = new bool[n];
        var queue = new int[n];
        parentEdge.AsSpan().Fill(-1);

        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var edgeIds = topology.EdgeIds;

        int head = 0, tail = 0;
        seen[source] = true;
        queue[tail++] = source;
        var found = source == target ? source : -1;
        while (found < 0 && head < tail)
        {
            var u = queue[head++];
            var next = cost[u] + 1;
            for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
            {
                var v = neighbors[slot];
                if (seen[v])
                {
                    continue;
                }

                seen[v] = true;
                cost[v] = next;
                parentEdge[v] = edgeIds[slot];
                queue[tail++] = v;
                if (v == target)
                {
                    found = v;
                    break;
                }
            }
        }

        return new Tree<int>(cost, parentEdge, seen, queue, tail, found);
    }

    /// <summary>Bellman-Ford over edges in insertion order; negative weights allowed.</summary>
    public static Tree<TCost> BellmanFord<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology,
        int source,
        Func<TEdge, TCost> weight,
        out List<int> negativeCycleVertices)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var n = topology.VertexCount;
        var m = topology.EdgeCount;
        var cost = new TCost[n];
        var parentEdge = new int[n];
        var reached = new bool[n];
        parentEdge.AsSpan().Fill(-1);
        reached[source] = true;

        var edges = topology.Edges;
        var sources = topology.Sources;
        var targets = topology.Targets;

        for (var round = 0; round < n - 1; round++)
        {
            var changed = false;
            for (var e = 0; e < m; e++)
            {
                var s = sources[e];
                if (!reached[s])
                {
                    continue;
                }

                var w = weight(edges[e]);
                RequireFinite(w);
                var candidate = checked(cost[s] + w);
                var t = targets[e];
                if (!reached[t] || candidate < cost[t])
                {
                    reached[t] = true;
                    cost[t] = candidate;
                    parentEdge[t] = e;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }

        var cycle = new List<int>();
        var marked = new bool[n];
        for (var e = 0; e < m; e++)
        {
            var s = sources[e];
            if (!reached[s])
            {
                continue;
            }

            var w = weight(edges[e]);
            RequireFinite(w);
            var candidate = checked(cost[s] + w);
            var t = targets[e];
            if (!reached[t] || candidate < cost[t])
            {
                Mark(s);
                Mark(t);
            }
        }

        negativeCycleVertices = cycle;
        return new Tree<TCost>(cost, parentEdge, reached, [], 0, -1);

        void Mark(int vertex)
        {
            if (!marked[vertex])
            {
                marked[vertex] = true;
                cycle.Add(vertex);
            }
        }
    }

    /// <summary>Single-source shortest paths in a directed acyclic graph, relaxing in topological order.</summary>
    public static Tree<TCost> Dag<TVertex, TEdge, TCost>(Topology<TVertex, TEdge> topology, int source, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var (order, count, _) = StructureCore.TopologicalOrder(topology);
        if (count != topology.VertexCount)
        {
            throw new InvalidOperationException("DAG shortest paths require an acyclic directed graph.");
        }

        var n = topology.VertexCount;
        var cost = new TCost[n];
        var parentEdge = new int[n];
        var reached = new bool[n];
        parentEdge.AsSpan().Fill(-1);
        reached[source] = true;

        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var edgeIds = topology.EdgeIds;
        var edges = topology.Edges;

        for (var i = 0; i < count; i++)
        {
            var u = order[i];
            if (!reached[u])
            {
                continue;
            }

            for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
            {
                var edge = edgeIds[slot];
                var w = weight(edges[edge]);
                RequireFinite(w);
                var candidate = checked(cost[u] + w);
                var v = neighbors[slot];
                if (!reached[v] || candidate < cost[v])
                {
                    reached[v] = true;
                    cost[v] = candidate;
                    parentEdge[v] = edge;
                }
            }
        }

        return new Tree<TCost>(cost, parentEdge, reached, [], 0, -1);
    }

    /// <summary>
    /// Floyd-Warshall over dense |V| x |V| matrices. Above <see cref="Parallelism.AllPairsVertexThreshold"/> vertices
    /// the rows of each round run in parallel; a negative cycle or an overflow repeats the run sequentially, so the
    /// result is always the sequential one.
    /// </summary>
    public static AllPairsShortestPathResult<TVertex, TEdge, TCost> FloydWarshall<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, Func<TEdge, TCost> weight, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var n = topology.VertexCount;
        var weights = new TCost[topology.EdgeCount];
        for (var e = 0; e < weights.Length; e++)
        {
            weights[e] = weight(topology.Edges[e]);
            RequireFinite(weights[e]);
        }

        if (Parallelism.UseParallel(n, Parallelism.AllPairsVertexThreshold))
        {
            try
            {
                var (distance, reachable, next) = InitialMatrices(topology, weights);
                for (var k = 0; k < n; k++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    RelaxRow(k, k, n, distance, reachable, next);
                    var round = k;
                    Parallel.For(0, n, new ParallelOptions { CancellationToken = cancellationToken }, i =>
                    {
                        if (i != round)
                        {
                            RelaxRow(i, round, n, distance, reachable, next);
                        }
                    });
                }

                if (!HasNegativeDiagonal(distance, n))
                {
                    return AllPairsResult.Create(topology, distance, reachable, next, hasNegativeCycle: false);
                }
            }
            catch (AggregateException exception) when (exception.InnerExceptions.All(inner => inner is OverflowException))
            {
                // Repeated sequentially below, which gives the sequential outcome for the overflow.
            }
        }

        return FloydWarshallSequential(topology, weights, cancellationToken);
    }

    private static AllPairsShortestPathResult<TVertex, TEdge, TCost> FloydWarshallSequential<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, TCost[] weights, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var n = topology.VertexCount;
        var (distance, reachable, next) = InitialMatrices(topology, weights);
        var hasNegativeCycle = false;
        try
        {
            for (var k = 0; k < n; k++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                for (var i = 0; i < n; i++)
                {
                    RelaxRow(i, k, n, distance, reachable, next);
                }
            }
        }
        catch (OverflowException) when (HasNegativeDiagonal(distance, n))
        {
            // Only a negative cycle drives distances unboundedly low; the values are meaningless past this point.
            hasNegativeCycle = true;
        }

        hasNegativeCycle |= HasNegativeDiagonal(distance, n);
        return AllPairsResult.Create(topology, distance, reachable, next, hasNegativeCycle);
    }

    private static (TCost[] Distance, bool[] Reachable, int[] Next) InitialMatrices<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, TCost[] weights)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var n = topology.VertexCount;
        var (distance, reachable, next) = AllocateMatrices<TCost>(n);
        for (var e = 0; e < weights.Length; e++)
        {
            var w = weights[e];
            var cell = (topology.Sources[e] * n) + topology.Targets[e];
            if (!reachable[cell] || w < distance[cell])
            {
                reachable[cell] = true;
                distance[cell] = w;
                next[cell] = e;
            }
        }

        return (distance, reachable, next);
    }

    /// <summary>One Floyd-Warshall step for row <paramref name="i"/>: paths from i that go through <paramref name="k"/>.</summary>
    private static void RelaxRow<TCost>(int i, int k, int n, TCost[] distance, bool[] reachable, int[] next)
        where TCost : struct, INumber<TCost>
    {
        var rowI = i * n;
        if (!reachable[rowI + k])
        {
            return;
        }

        var rowK = k * n;
        var ik = distance[rowI + k];
        var hop = next[rowI + k];
        for (var j = 0; j < n; j++)
        {
            if (!reachable[rowK + j])
            {
                continue;
            }

            var candidate = checked(ik + distance[rowK + j]);
            if (!TCost.IsFinite(candidate))
            {
                continue;
            }

            var cell = rowI + j;
            if (!reachable[cell] || candidate < distance[cell])
            {
                reachable[cell] = true;
                distance[cell] = candidate;
                next[cell] = hop;
            }
        }
    }

    /// <summary>Johnson's algorithm: Bellman-Ford potentials, then Dijkstra from every vertex on reweighted edges.</summary>
    public static AllPairsShortestPathResult<TVertex, TEdge, TCost> Johnson<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, Func<TEdge, TCost> weight, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var n = topology.VertexCount;
        var m = topology.EdgeCount;
        var sources = topology.Sources;
        var targets = topology.Targets;

        var weights = new TCost[m];
        for (var e = 0; e < m; e++)
        {
            weights[e] = weight(topology.Edges[e]);
            RequireFinite(weights[e]);
        }

        var potential = new TCost[n];
        for (var round = 0; round < n - 1; round++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            cancellationToken.ThrowIfCancellationRequested();
            var changed = false;
            for (var e = 0; e < m; e++)
            {
                var candidate = checked(potential[sources[e]] + weights[e]);
                if (candidate < potential[targets[e]])
                {
                    potential[targets[e]] = candidate;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }

        for (var e = 0; e < m; e++)
        {
            if (checked(potential[sources[e]] + weights[e]) < potential[targets[e]])
            {
                throw new InvalidOperationException("Johnson shortest paths require a graph without negative cycles.");
            }
        }

        var tolerance = TCost.CreateSaturating(1e-12);
        var reweighted = new TCost[m];
        for (var e = 0; e < m; e++)
        {
            var w = checked(weights[e] + potential[sources[e]] - potential[targets[e]]);
            if (w < TCost.Zero)
            {
                w = w > -tolerance
                    ? TCost.Zero
                    : throw new InvalidOperationException("Johnson reweighting produced a negative edge, indicating inconsistent input weights.");
            }

            reweighted[e] = w;
        }

        var reweightedEdges = new ArrayWeights<TCost>(reweighted);

        // Each source fills its own row, so the rows can be computed in any order, also in parallel. An exception in
        // the parallel run repeats the run sequentially, which throws what the sequential order meets first.
        if (Parallelism.UseParallel(n, Parallelism.AllPairsVertexThreshold))
        {
            var (distance, reachable, next) = AllocateMatrices<TCost>(n);
            try
            {
                Parallel.For(
                    0,
                    n,
                    new ParallelOptions { CancellationToken = cancellationToken },
                    () => new int[n],
                    (s, _, firstEdge) =>
                    {
                        JohnsonRow(topology, reweightedEdges, potential, s, firstEdge, distance, reachable, next);
                        return firstEdge;
                    },
                    _ => { });
                return AllPairsResult.Create(topology, distance, reachable, next, hasNegativeCycle: false);
            }
            catch (AggregateException)
            {
                // Repeated sequentially below.
            }
        }

        {
            var (distance, reachable, next) = AllocateMatrices<TCost>(n);
            var firstEdge = new int[n];
            for (var s = 0; s < n; s++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                JohnsonRow(topology, reweightedEdges, potential, s, firstEdge, distance, reachable, next);
            }

            return AllPairsResult.Create(topology, distance, reachable, next, hasNegativeCycle: false);
        }
    }

    /// <summary>Fills row <paramref name="s"/> of the Johnson matrices from one Dijkstra run on the reweighted edges.</summary>
    private static void JohnsonRow<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology,
        ArrayWeights<TCost> reweighted,
        TCost[] potential,
        int s,
        int[] firstEdge,
        TCost[] distance,
        bool[] reachable,
        int[] next)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var n = topology.VertexCount;
        var tree = Dijkstra<TVertex, TEdge, TCost, ArrayWeights<TCost>>(topology, s, reweighted, target: -1, heuristic: null);
        var row = s * n;
        for (var i = 0; i < tree.SettledCount; i++)
        {
            var v = tree.SettleOrder[i];
            if (v == s)
            {
                firstEdge[v] = -1;
            }
            else
            {
                var parentEdge = tree.ParentEdge[v];
                var parent = topology.Sources[parentEdge];
                firstEdge[v] = parent == s ? parentEdge : firstEdge[parent];
            }

            reachable[row + v] = true;
            distance[row + v] = checked(tree.Cost[v] - potential[s] + potential[v]);
            next[row + v] = firstEdge[v];
        }
    }

    /// <summary>Validates a heuristic value.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static TCost Heuristic<TVertex, TCost>(Func<TVertex, TCost> heuristic, TVertex vertex)
        where TCost : struct, INumber<TCost>
    {
        var value = heuristic(vertex);
        if (!TCost.IsFinite(value))
        {
            ThrowHeuristicNotFinite();
        }

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void RequireNonNegative<TCost>(TCost weight)
        where TCost : struct, INumber<TCost>
    {
        if (!TCost.IsFinite(weight))
        {
            ThrowWeightNotFinite();
        }

        if (weight < TCost.Zero)
        {
            ThrowWeightNegative();
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void RequireFinite<TCost>(TCost weight)
        where TCost : struct, INumber<TCost>
    {
        if (!TCost.IsFinite(weight))
        {
            ThrowWeightNotFinite();
        }
    }

    /// <summary>
    /// Allocates the distance, reachability and first-edge matrices: <c>Next[i * n + j]</c> is the id of the first edge
    /// on a shortest path from <c>i</c> to <c>j</c>, or -1 on the diagonal and for unreachable pairs.
    /// </summary>
    private static (TCost[] Distance, bool[] Reachable, int[] Next) AllocateMatrices<TCost>(int n)
    {
        var cells = checked(n * n);
        var distance = new TCost[cells];
        var reachable = new bool[cells];
        var next = new int[cells];
        next.AsSpan().Fill(-1);
        for (var v = 0; v < n; v++)
        {
            reachable[(v * n) + v] = true;
        }

        return (distance, reachable, next);
    }

    private static bool HasNegativeDiagonal<TCost>(TCost[] distance, int n)
        where TCost : struct, INumber<TCost>
    {
        for (var v = 0; v < n; v++)
        {
            if (distance[(v * n) + v] < TCost.Zero)
            {
                return true;
            }
        }

        return false;
    }

    private static void ThrowWeightNotFinite() =>
        throw new ArgumentOutOfRangeException(WeightParameter, "Edge weights must be finite numbers.");

    private static void ThrowWeightNegative() =>
        throw new ArgumentOutOfRangeException(WeightParameter, "Edge weights must be non-negative.");

    private static void ThrowHeuristicNotFinite() =>
        throw new ArgumentOutOfRangeException(HeuristicParameter, "Heuristic values must be finite numbers.");
}
