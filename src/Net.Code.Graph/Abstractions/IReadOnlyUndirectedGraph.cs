namespace Net.Code.Graph.Abstractions;

/// <summary>
/// Represents a read-only undirected graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public interface IReadOnlyUndirectedGraph<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    /// <summary>
    /// Gets the comparer that defines vertex identity in this graph. Algorithms use it for every vertex lookup.
    /// </summary>
    IEqualityComparer<TVertex> VertexComparer { get; }

    /// <summary>
    /// Gets all vertices in the graph.
    /// </summary>
    IEnumerable<TVertex> Vertices { get; }

    /// <summary>
    /// Gets all edges in the graph.
    /// </summary>
    IEnumerable<TEdge> Edges { get; }

    /// <summary>
    /// Gets the number of vertices.
    /// </summary>
    int VertexCount { get; }

    /// <summary>
    /// Gets the number of edges.
    /// </summary>
    int EdgeCount { get; }

    /// <summary>
    /// Determines whether the graph contains a vertex.
    /// </summary>
    /// <param name="vertex">The vertex to check.</param>
    /// <returns><see langword="true"/> if the vertex exists; otherwise <see langword="false"/>.</returns>
    bool ContainsVertex(TVertex vertex);

    /// <summary>
    /// Gets all edges adjacent to a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Adjacent edges. If the vertex is unknown, an empty sequence is returned.</returns>
    IEnumerable<TEdge> AdjacentEdges(TVertex vertex);
}
