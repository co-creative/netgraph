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
    /// <returns>Matching result.</returns>
    public MatchingResult<TVertex, TEdge> GreedyMaximal() =>
        _graph.GreedyMaximalMatching();

    /// <summary>
    /// Computes a maximum bipartite matching with Hopcroft-Karp.
    /// </summary>
    /// <param name="isLeftPartition">Predicate for left partition membership.</param>
    /// <param name="cancellationToken">A token that cancels the search between phases.</param>
    /// <returns>Matching result.</returns>
    public MatchingResult<TVertex, TEdge> HopcroftKarp(
        Func<TVertex, bool> isLeftPartition,
        CancellationToken cancellationToken = default) =>
        _graph.HopcroftKarpMaximumBipartiteMatching(isLeftPartition, cancellationToken);
}
