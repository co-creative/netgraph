namespace Net.Code.Graph.Abstractions;

/// <summary>
/// Represents a mutable undirected graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public interface IMutableUndirectedGraph<TVertex, TEdge> : IReadOnlyUndirectedGraph<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    /// <summary>
    /// Adds a vertex to the graph.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns><see langword="true"/> when added; otherwise <see langword="false"/>.</returns>
    bool AddVertex(TVertex vertex);

    /// <summary>
    /// Adds an edge to the graph.
    /// </summary>
    /// <param name="edge">The edge.</param>
    /// <returns><see langword="true"/> when added; otherwise <see langword="false"/>.</returns>
    bool AddEdge(TEdge edge);

    /// <summary>
    /// Removes a vertex and every edge that touches it.
    /// </summary>
    /// <param name="vertex">The vertex to remove.</param>
    /// <returns><see langword="true"/> when the vertex was found and removed; otherwise <see langword="false"/>.</returns>
    bool RemoveVertex(TVertex vertex);

    /// <summary>
    /// Removes the first edge, in insertion order, that equals <paramref name="edge"/>.
    /// </summary>
    /// <param name="edge">The edge to remove; it is compared with the edge type's own equality.</param>
    /// <returns><see langword="true"/> when a matching edge was found and removed; otherwise <see langword="false"/>.</returns>
    bool RemoveEdge(TEdge edge);
}
