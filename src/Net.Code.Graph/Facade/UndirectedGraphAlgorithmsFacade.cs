using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph;

/// <summary>
/// Algorithm groups for an undirected graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedGraphAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedGraphAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Gets structure-analysis algorithms.
    /// </summary>
    /// <returns>Structure-analysis facade.</returns>
    public UndirectedStructureAlgorithmsFacade<TVertex, TEdge> Structure() => new(_graph);

    /// <summary>
    /// Gets matching algorithms.
    /// </summary>
    /// <returns>Matching facade.</returns>
    public UndirectedMatchingAlgorithmsFacade<TVertex, TEdge> Matching() => new(_graph);

    /// <summary>
    /// Gets measurement algorithms.
    /// </summary>
    /// <returns>Measurement facade.</returns>
    public UndirectedMeasurementAlgorithmsFacade<TVertex, TEdge> Measurements() => new(_graph);

    /// <summary>
    /// Gets minimum spanning tree algorithms.
    /// </summary>
    /// <returns>Spanning tree facade.</returns>
    public UndirectedSpanningTreeAlgorithmsFacade<TVertex, TEdge> SpanningTrees() => new(_graph);
}
