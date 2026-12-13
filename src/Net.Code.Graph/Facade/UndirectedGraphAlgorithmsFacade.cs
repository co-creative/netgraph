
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

    /// <summary>
    /// Gets coloring algorithms.
    /// </summary>
    /// <returns>Coloring facade.</returns>
    public UndirectedColoringAlgorithmsFacade<TVertex, TEdge> Coloring() => new(_graph);

    /// <summary>
    /// Gets connectivity resilience algorithms.
    /// </summary>
    /// <returns>Resilience facade.</returns>
    public UndirectedResilienceAlgorithmsFacade<TVertex, TEdge> Resilience() => new(_graph);

    /// <summary>
    /// Gets ranking and centrality algorithms.
    /// </summary>
    /// <returns>Ranking facade.</returns>
    public UndirectedRankingAlgorithmsFacade<TVertex, TEdge> Ranking() => new(_graph);

    /// <summary>
    /// Gets community detection algorithms.
    /// </summary>
    /// <returns>Community detection facade.</returns>
    public UndirectedCommunityAlgorithmsFacade<TVertex, TEdge> Communities() => new(_graph);

    /// <summary>
    /// Gets clique and vertex cover algorithms.
    /// </summary>
    /// <returns>Clique facade.</returns>
    public UndirectedCliqueAlgorithmsFacade<TVertex, TEdge> Cliques() => new(_graph);
}
