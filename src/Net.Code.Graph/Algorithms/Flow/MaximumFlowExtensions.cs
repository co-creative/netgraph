using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.Flow;

/// <summary>
/// Maximum flow algorithms for directed graphs.
/// </summary>
public static class MaximumFlowExtensions
{
    /// <summary>
    /// Computes the maximum flow and a minimum cut using the Edmonds-Karp algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The directed graph.</param>
    /// <param name="source">Source vertex.</param>
    /// <param name="sink">Sink vertex.</param>
    /// <param name="capacitySelector">Edge capacity selector.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Maximum flow result including min-cut information.</returns>
    public static MaxFlowResult<TVertex, TEdge> EdmondsKarpMaxFlow<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        TVertex sink,
        Func<TEdge, double> capacitySelector,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sink);
        ArgumentNullException.ThrowIfNull(capacitySelector);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;

        if (!graph.ContainsVertex(source))
        {
            throw new ArgumentException("The source vertex must exist in the graph.", nameof(source));
        }

        if (!graph.ContainsVertex(sink))
        {
            throw new ArgumentException("The sink vertex must exist in the graph.", nameof(sink));
        }

        if (comparer.Equals(source, sink))
        {
            throw new ArgumentException("Source and sink must be different vertices.", nameof(sink));
        }

        var residualByVertex = BuildResidualNetwork(graph, capacitySelector, comparer, out var originalEdges);

        double maxFlow = 0d;
        while (TryFindAugmentingPath(residualByVertex, source, sink, comparer, out var path))
        {
            var bottleneck = path.Min(arc => arc.Capacity);
            foreach (var arc in path)
            {
                arc.Capacity -= bottleneck;
                arc.Reverse!.Capacity += bottleneck;
            }

            maxFlow += bottleneck;
        }

        var sourcePartition = ComputeSourcePartition(residualByVertex, source, comparer);
        var sinkPartition = residualByVertex.Keys
            .Where(vertex => !sourcePartition.Contains(vertex))
            .ToArray();

        var minCutEdges = originalEdges
            .Where(item => sourcePartition.Contains(item.Edge.Source) && !sourcePartition.Contains(item.Edge.Target))
            .Select(item => item.Edge)
            .ToArray();

        var edgeFlows = originalEdges
            .Select(item => new EdgeFlow<TEdge>(item.Edge, NormalizeFlow(item.InitialCapacity - item.ForwardArc.Capacity)))
            .ToArray();

        return new MaxFlowResult<TVertex, TEdge>(
            maxFlow,
            edgeFlows,
            minCutEdges,
            sourcePartition,
            sinkPartition);
    }

    private static Dictionary<TVertex, List<ResidualArc<TVertex, TEdge>>> BuildResidualNetwork<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> capacitySelector,
        IEqualityComparer<TVertex> comparer,
        out List<OriginalEdgeState<TVertex, TEdge>> originalEdges)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var residualByVertex = new Dictionary<TVertex, List<ResidualArc<TVertex, TEdge>>>(comparer);
        originalEdges = new List<OriginalEdgeState<TVertex, TEdge>>();

        void EnsureVertex(TVertex vertex)
        {
            if (!residualByVertex.ContainsKey(vertex))
            {
                residualByVertex.Add(vertex, []);
            }
        }

        foreach (var vertex in graph.Vertices)
        {
            EnsureVertex(vertex);
        }

        foreach (var edge in graph.Edges)
        {
            EnsureVertex(edge.Source);
            EnsureVertex(edge.Target);

            var capacity = capacitySelector(edge);
            EnsureNonNegativeCapacity(capacity, nameof(capacitySelector));

            var forwardArc = new ResidualArc<TVertex, TEdge>(edge.Source, edge.Target, capacity);
            var reverseArc = new ResidualArc<TVertex, TEdge>(edge.Target, edge.Source, 0d);
            forwardArc.Reverse = reverseArc;
            reverseArc.Reverse = forwardArc;

            residualByVertex[edge.Source].Add(forwardArc);
            residualByVertex[edge.Target].Add(reverseArc);

            originalEdges.Add(new OriginalEdgeState<TVertex, TEdge>(edge, capacity, forwardArc));
        }

        return residualByVertex;
    }

    private static bool TryFindAugmentingPath<TVertex, TEdge>(
        IReadOnlyDictionary<TVertex, List<ResidualArc<TVertex, TEdge>>> residualByVertex,
        TVertex source,
        TVertex sink,
        IEqualityComparer<TVertex> comparer,
        out List<ResidualArc<TVertex, TEdge>> path)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var queue = new Queue<TVertex>();
        var visited = new HashSet<TVertex>(comparer);
        var parentArcByVertex = new Dictionary<TVertex, ResidualArc<TVertex, TEdge>>(comparer);

        queue.Enqueue(source);
        visited.Add(source);

        while (queue.Count > 0 && !visited.Contains(sink))
        {
            var vertex = queue.Dequeue();
            if (!residualByVertex.TryGetValue(vertex, out var arcs))
            {
                continue;
            }

            foreach (var arc in arcs)
            {
                if (arc.Capacity <= 0d || !visited.Add(arc.Target))
                {
                    continue;
                }

                parentArcByVertex[arc.Target] = arc;
                queue.Enqueue(arc.Target);

                if (comparer.Equals(arc.Target, sink))
                {
                    break;
                }
            }
        }

        if (!visited.Contains(sink))
        {
            path = [];
            return false;
        }

        path = [];
        var current = sink;
        while (!comparer.Equals(current, source))
        {
            if (!parentArcByVertex.TryGetValue(current, out var parentArc))
            {
                path = [];
                return false;
            }

            path.Add(parentArc);
            current = parentArc.Source;
        }

        path.Reverse();
        return true;
    }

    private static IReadOnlyCollection<TVertex> ComputeSourcePartition<TVertex, TEdge>(
        IReadOnlyDictionary<TVertex, List<ResidualArc<TVertex, TEdge>>> residualByVertex,
        TVertex source,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var reachable = new HashSet<TVertex>(comparer);
        var queue = new Queue<TVertex>();
        queue.Enqueue(source);
        reachable.Add(source);

        while (queue.Count > 0)
        {
            var vertex = queue.Dequeue();
            if (!residualByVertex.TryGetValue(vertex, out var arcs))
            {
                continue;
            }

            foreach (var arc in arcs)
            {
                if (arc.Capacity > 0d && reachable.Add(arc.Target))
                {
                    queue.Enqueue(arc.Target);
                }
            }
        }

        return reachable.ToArray();
    }

    private static void EnsureNonNegativeCapacity(double capacity, string parameterName)
    {
        if (double.IsNaN(capacity) || double.IsInfinity(capacity))
        {
            throw new ArgumentOutOfRangeException(parameterName, "Capacities must be finite numbers.");
        }

        if (capacity < 0d)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Capacities must be non-negative.");
        }
    }

    private static double NormalizeFlow(double flow)
    {
        const double epsilon = 1e-12;
        if (Math.Abs(flow) < epsilon)
        {
            return 0d;
        }

        return flow;
    }

    private sealed class ResidualArc<TVertex, TEdge>
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        public ResidualArc(TVertex source, TVertex target, double capacity)
        {
            Source = source;
            Target = target;
            Capacity = capacity;
        }

        public TVertex Source { get; }

        public TVertex Target { get; }

        public double Capacity { get; set; }

        public ResidualArc<TVertex, TEdge>? Reverse { get; set; }
    }

    private readonly record struct OriginalEdgeState<TVertex, TEdge>(
        TEdge Edge,
        double InitialCapacity,
        ResidualArc<TVertex, TEdge> ForwardArc)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>;
}
