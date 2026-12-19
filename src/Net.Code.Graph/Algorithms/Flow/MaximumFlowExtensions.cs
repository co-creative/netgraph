using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Maximum flow algorithms for directed graphs.
/// </summary>
public static class MaximumFlowExtensions
{
    /// <summary>
    /// Computes the maximum flow and a minimum cut using the Edmonds-Karp algorithm.
    /// </summary>
    /// <remarks>
    /// Each augmenting path is a shortest path in the residual network, found breadth-first with edges in insertion
    /// order, so the result is deterministic. The source partition lists vertices in the order that search reaches
    /// them; the sink partition, the minimum cut and the edge flows follow insertion order. Runs in O(|V| · |E|²).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The directed graph.</param>
    /// <param name="source">Source vertex.</param>
    /// <param name="sink">Sink vertex.</param>
    /// <param name="capacitySelector">Edge capacity selector; capacities must be finite and non-negative.</param>
    /// <param name="cancellationToken">A token that cancels the computation between augmenting paths.</param>
    /// <returns>Maximum flow result including min-cut information.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="source"/> or <paramref name="sink"/> is not in the graph, or they are the same vertex.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">A capacity is negative or not finite.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static MaxFlowResult<TVertex, TEdge> EdmondsKarpMaxFlow<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        TVertex sink,
        Func<TEdge, double> capacitySelector,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sink);
        ArgumentNullException.ThrowIfNull(capacitySelector);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        var t = topology.GetRequiredId(sink, nameof(sink), "sink vertex");
        if (s == t)
        {
            throw new ArgumentException("Source and sink must be different vertices.", nameof(sink));
        }

        var edgeCount = topology.EdgeCount;
        var capacities = new double[edgeCount];
        for (var e = 0; e < edgeCount; e++)
        {
            capacities[e] = capacitySelector(topology.Edges[e]);
            if (!double.IsFinite(capacities[e]))
            {
                throw new ArgumentOutOfRangeException(nameof(capacitySelector), "Capacities must be finite numbers.");
            }

            if (capacities[e] < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(capacitySelector), "Capacities must be non-negative.");
            }
        }

        var network = new ResidualNetwork<double>(
            topology.VertexCount,
            topology.Sources.AsSpan(0, edgeCount),
            topology.Targets.AsSpan(0, edgeCount),
            capacities);
        var maxFlow = network.MaxFlow(s, t, double.PositiveInfinity, cancellationToken);

        var order = new int[topology.VertexCount];
        var reached = network.ReachableFrom(s, order);
        var sourcePartition = StructureCore.ToVertices(topology, order, reached);
        var sinkPartition = new List<TVertex>(topology.VertexCount - reached);
        for (var v = 0; v < topology.VertexCount; v++)
        {
            if (!network.WasReached(v))
            {
                sinkPartition.Add(topology.Vertices[v]);
            }
        }

        var minCutEdges = new List<TEdge>();
        var edgeFlows = new EdgeFlow<TEdge>[edgeCount];
        for (var e = 0; e < edgeCount; e++)
        {
            var edge = topology.Edges[e];
            if (network.WasReached(topology.Sources[e]) && !network.WasReached(topology.Targets[e]))
            {
                minCutEdges.Add(edge);
            }

            edgeFlows[e] = new EdgeFlow<TEdge>(edge, NormalizeFlow(capacities[e] - network.Residual(2 * e)));
        }

        return new MaxFlowResult<TVertex, TEdge>(topology.Vertices[s], topology.Vertices[t], maxFlow, edgeFlows, minCutEdges, sourcePartition, sinkPartition);
    }

    /// <summary>Reports a flow that rounding left within 1e-12 of zero as exactly zero.</summary>
    private static double NormalizeFlow(double flow) => Math.Abs(flow) < 1e-12 ? 0d : flow;
}
