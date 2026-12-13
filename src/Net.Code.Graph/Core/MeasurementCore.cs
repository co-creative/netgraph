namespace Net.Code.Graph.Core;

/// <summary>Degree and distance measurements on a <see cref="Topology{TVertex, TEdge}"/>.</summary>
internal static class MeasurementCore
{
    /// <summary>
    /// Vertex count from which <see cref="Eccentricities"/> runs its searches in parallel, on a machine with more than
    /// one processor. Measured with <c>DistanceMetricsThresholdBenchmarks</c>; see docs/PERFORMANCE.md.
    /// </summary>
    public const int ParallelThreshold = 32;

    private const string WeightParameter = "weight";

    /// <summary>Why a search stopped early: an edge weight it examined was invalid.</summary>
    private enum WeightError : byte
    {
        None,
        NotFinite,
        Negative,
    }

    /// <summary>
    /// The number of edge ends at every vertex: out-degrees of a directed topology, or degrees of an undirected one,
    /// where a self-loop counts two.
    /// </summary>
    public static int[] Degrees<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var degrees = new int[topology.VertexCount];
        for (var v = 0; v < degrees.Length; v++)
        {
            degrees[v] = Degree(topology, v);
        }

        return degrees;
    }

    /// <inheritdoc cref="Degrees"/>
    public static int Degree<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int vertex)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var degree = topology.Degree(vertex);
        if (topology.IsUndirected)
        {
            for (var slot = topology.Offsets[vertex]; slot < topology.Offsets[vertex + 1]; slot++)
            {
                if (topology.Neighbors[slot] == vertex)
                {
                    degree++;
                }
            }
        }

        return degree;
    }

    /// <summary>Evaluates the weight of every edge once, in edge id order. Invalid weights are rejected only when a search reaches them.</summary>
    public static double[] EvaluateWeights<TVertex, TEdge>(Topology<TVertex, TEdge> topology, Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var weights = new double[topology.EdgeCount];
        for (var e = 0; e < weights.Length; e++)
        {
            weights[e] = weight(topology.Edges[e]);
        }

        return weights;
    }

    /// <summary>The eccentricity of one vertex: its largest distance, or positive infinity when it does not reach every vertex.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The search examined a negative or non-finite weight.</exception>
    public static double Eccentricity<TVertex, TEdge>(Topology<TVertex, TEdge> topology, double[] weights, int source)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var search = new Search(topology.VertexCount);
        ThrowIfInvalid(search.Run(topology, weights, source, out var eccentricity));
        return eccentricity;
    }

    /// <summary>
    /// The eccentricity of every vertex, from one Dijkstra search per vertex. The searches are independent, so in
    /// parallel each one writes only its own entry and the result does not depend on the schedule. When searches meet
    /// an invalid weight, the error of the first such source in id order is thrown, as a sequential run would.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A search examined a negative or non-finite weight.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static double[] Eccentricities<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        double[] weights,
        bool parallel,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var eccentricities = new double[n];
        if (!parallel)
        {
            var search = new Search(n);
            for (var source = 0; source < n; source++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ThrowIfInvalid(search.Run(topology, weights, source, out eccentricities[source]));
            }

            return eccentricities;
        }

        var errors = new WeightError[n];
        Parallel.For(
            0,
            n,
            new ParallelOptions { CancellationToken = cancellationToken },
            () => new Search(n),
            (source, _, search) =>
            {
                errors[source] = search.Run(topology, weights, source, out eccentricities[source]);
                return search;
            },
            _ => { });

        foreach (var error in errors)
        {
            ThrowIfInvalid(error);
        }

        return eccentricities;
    }

    private static void ThrowIfInvalid(WeightError error)
    {
        switch (error)
        {
            case WeightError.NotFinite:
                throw new ArgumentOutOfRangeException(WeightParameter, "Edge weights must be finite numbers.");
            case WeightError.Negative:
                throw new ArgumentOutOfRangeException(WeightParameter, "Edge weights must be non-negative.");
        }
    }

    /// <summary>Reusable state of a distance-only Dijkstra search; one per thread.</summary>
    private sealed class Search(int vertexCount)
    {
        private readonly double[] _distance = new double[vertexCount];
        private readonly bool[] _seen = new bool[vertexCount];
        private readonly bool[] _final = new bool[vertexCount];
        private MinHeap<double> _heap = new(Math.Min(vertexCount, 1024));

        /// <summary>
        /// Settles vertices in order of distance, ties in discovery order, and checks every weight it examines, like
        /// <c>Dijkstra</c>. Stops at the first invalid weight.
        /// </summary>
        public WeightError Run<TVertex, TEdge>(Topology<TVertex, TEdge> topology, double[] weights, int source, out double eccentricity)
            where TVertex : notnull
            where TEdge : IEdge<TVertex>
        {
            Array.Clear(_seen);
            Array.Clear(_final);
            _heap.Clear();
            var offsets = topology.Offsets;
            var neighbors = topology.Neighbors;
            var edgeIds = topology.EdgeIds;

            _distance[source] = 0d;
            _seen[source] = true;
            _heap.Push(source, 0d);
            var settled = 0;
            var farthest = 0d;
            while (_heap.TryPop(out var u, out _))
            {
                if (_final[u])
                {
                    continue;
                }

                _final[u] = true;
                settled++;
                var distanceU = _distance[u];
                farthest = Math.Max(farthest, distanceU);
                for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
                {
                    var weight = weights[edgeIds[slot]];
                    if (!double.IsFinite(weight))
                    {
                        eccentricity = double.NaN;
                        return WeightError.NotFinite;
                    }

                    if (weight < 0d)
                    {
                        eccentricity = double.NaN;
                        return WeightError.Negative;
                    }

                    var v = neighbors[slot];
                    if (_final[v])
                    {
                        continue;
                    }

                    var candidate = distanceU + weight;
                    if (_seen[v] && candidate >= _distance[v])
                    {
                        continue;
                    }

                    _seen[v] = true;
                    _distance[v] = candidate;
                    _heap.Push(v, candidate);
                }
            }

            eccentricity = settled == topology.VertexCount ? farthest : double.PositiveInfinity;
            return WeightError.None;
        }
    }
}
