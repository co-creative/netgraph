using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Matching;

namespace Net.Code.Graph;

/// <summary>
/// Matching algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedMatchingAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedMatchingAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes a greedy maximal matching.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Matching result.</returns>
    public MatchingResult<TVertex, TEdge> GreedyMaximalMatching(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.GreedyMaximalMatching(vertexComparer);
}
