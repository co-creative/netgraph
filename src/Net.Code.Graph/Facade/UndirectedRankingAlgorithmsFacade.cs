using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Ranking;

namespace Net.Code.Graph;

/// <summary>
/// Ranking and centrality algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedRankingAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedRankingAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes PageRank.
    /// </summary>
    /// <param name="options">PageRank options.</param>
    /// <returns>PageRank result.</returns>
    public PageRankResult<TVertex> PageRank(
        PageRankOptions<TVertex>? options = null) =>
        _graph.PageRank(options);

    /// <summary>
    /// Computes closeness and betweenness centrality.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Centrality metrics result.</returns>
    public CentralityMetricsResult<TVertex> CentralityMetrics(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.CentralityMetrics(vertexComparer);
}
