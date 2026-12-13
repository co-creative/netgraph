namespace Net.Code.Graph;

/// <summary>
/// Clique and vertex cover algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedCliqueAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedCliqueAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Enumerates the maximal cliques (Bron–Kerbosch with pivoting).
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the enumeration.</param>
    /// <returns>A lazily evaluated sequence of maximal cliques.</returns>
    public IEnumerable<IReadOnlyList<TVertex>> Maximal(CancellationToken cancellationToken = default) =>
        _graph.MaximalCliques(cancellationToken);

    /// <summary>
    /// Finds a maximum clique.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>The vertices of a maximum clique.</returns>
    public IReadOnlyList<TVertex> Maximum(CancellationToken cancellationToken = default) =>
        _graph.MaximumClique(cancellationToken);

    /// <summary>
    /// Finds a vertex cover at most twice the size of the smallest.
    /// </summary>
    /// <returns>The vertices of the cover.</returns>
    public IReadOnlyList<TVertex> ApproximateMinimumVertexCover() =>
        _graph.ApproximateMinimumVertexCover();
}
