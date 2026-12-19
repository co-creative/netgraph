
using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Algorithms.Flow;

/// <summary>
/// Represents the result of a maximum flow / minimum cut computation.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class MaxFlowResult<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    internal MaxFlowResult(
        TVertex source,
        TVertex sink,
        double maxFlow,
        IReadOnlyList<EdgeFlow<TEdge>> edgeFlows,
        IReadOnlyList<TEdge> minCutEdges,
        IReadOnlyCollection<TVertex> sourcePartition,
        IReadOnlyCollection<TVertex> sinkPartition)
    {
        ArgumentNullException.ThrowIfNull(edgeFlows);
        ArgumentNullException.ThrowIfNull(minCutEdges);
        ArgumentNullException.ThrowIfNull(sourcePartition);
        ArgumentNullException.ThrowIfNull(sinkPartition);

        Source = source;
        Sink = sink;
        MaxFlow = maxFlow;
        EdgeFlows = ReadOnlyResults.List(edgeFlows);
        MinCutEdges = ReadOnlyResults.List(minCutEdges);
        SourcePartition = ReadOnlyResults.Collection(sourcePartition);
        SinkPartition = ReadOnlyResults.Collection(sinkPartition);
    }

    /// <summary>Gets the source vertex the flow leaves.</summary>
    public TVertex Source { get; }

    /// <summary>Gets the sink vertex the flow enters.</summary>
    public TVertex Sink { get; }

    /// <summary>
    /// Gets the maximum flow value from source to sink.
    /// </summary>
    public double MaxFlow { get; }

    /// <summary>
    /// Gets computed flow values for original graph edges.
    /// </summary>
    public IReadOnlyList<EdgeFlow<TEdge>> EdgeFlows { get; }

    /// <summary>
    /// Gets edges crossing from the source-side partition to the sink-side partition.
    /// </summary>
    public IReadOnlyList<TEdge> MinCutEdges { get; }

    /// <summary>
    /// Gets the source-side partition in the residual graph.
    /// </summary>
    public IReadOnlyCollection<TVertex> SourcePartition { get; }

    /// <summary>
    /// Gets the sink-side partition in the residual graph.
    /// </summary>
    public IReadOnlyCollection<TVertex> SinkPartition { get; }

    /// <summary>
    /// Checks this result against <paramref name="graph"/> and proves the flow maximum and the cut minimum, in O(V + E).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The checker pairs <see cref="EdgeFlows"/> with the graph's edges by position (both follow edge insertion order,
    /// so parallel edges stay apart). It checks that every flow is between zero and the edge's capacity, that flow is
    /// conserved at every vertex other than the source and sink, that <see cref="MaxFlow"/> equals the net flow out
    /// of the source, that the source and sink are on different sides of the partition, that every edge from the
    /// source side to the sink side is saturated and every edge back carries no flow, and that <see cref="MaxFlow"/>
    /// equals the capacity of that cut. A flow whose value equals the capacity of a cut is maximum, and the cut is
    /// minimum, so the claim is <see cref="CertificateClaim.Optimal"/>.
    /// </para>
    /// <para>Values are compared with a relative tolerance: a &lt;= b holds when a - b &lt;= tolerance · max(1, |a|, |b|).</para>
    /// </remarks>
    /// <param name="graph">The graph to check against.</param>
    /// <param name="capacity">Gets the capacity of an edge; use the selector the algorithm used.</param>
    /// <param name="tolerance">The relative tolerance for comparing flows and capacities.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="capacity"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or not finite.</exception>
    public VerificationResult<TVertex, TEdge> Verify(IReadOnlyDirectedGraph<TVertex, TEdge> graph, Func<TEdge, double> capacity, double tolerance = CostTolerance.Default) =>
        FlowChecker.Check(this, CheckGraph<TVertex, TEdge>.Of(graph), capacity, tolerance);
}
