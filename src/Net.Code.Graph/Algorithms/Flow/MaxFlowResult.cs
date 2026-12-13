using Net.Code.Graph.Abstractions;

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

        MaxFlow = maxFlow;
        EdgeFlows = ReadOnlyResults.List(edgeFlows);
        MinCutEdges = ReadOnlyResults.List(minCutEdges);
        SourcePartition = ReadOnlyResults.Collection(sourcePartition);
        SinkPartition = ReadOnlyResults.Collection(sinkPartition);
    }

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
}
