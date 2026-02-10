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
}
