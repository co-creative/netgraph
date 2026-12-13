using Net.Code.Graph.Algorithms.Ranking;

namespace Net.Code.Graph;

/// <summary>
/// Ranking and centrality algorithms for a directed graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class DirectedRankingAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _graph;

    internal DirectedRankingAlgorithmsFacade(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes PageRank.
    /// </summary>
    /// <param name="options">PageRank options.</param>
    /// <param name="cancellationToken">A token that cancels the computation between iterations.</param>
    /// <returns>PageRank result.</returns>
    public PageRankResult<TVertex> PageRank(
        PageRankOptions<TVertex>? options = null,
        CancellationToken cancellationToken = default) =>
        _graph.PageRank(options, cancellationToken);

    /// <summary>
    /// Computes closeness and betweenness centrality.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>Centrality metrics result.</returns>
    public CentralityMetricsResult<TVertex> CentralityMetrics(CancellationToken cancellationToken = default) =>
        _graph.CentralityMetrics(cancellationToken);
}
