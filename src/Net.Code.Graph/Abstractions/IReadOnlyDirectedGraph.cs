namespace Net.Code.Graph.Abstractions;

/// <summary>
/// Represents a read-only directed graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public interface IReadOnlyDirectedGraph<TVertex, TEdge>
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
    /// Gets the number of vertices in the graph.
    /// </summary>
    int VertexCount { get; }

    /// <summary>
    /// Gets the number of edges in the graph.
    /// </summary>
    int EdgeCount { get; }

    /// <summary>
    /// Determines whether a vertex exists in the graph.
    /// </summary>
    /// <param name="vertex">The vertex to check.</param>
    /// <returns><see langword="true"/> if the vertex exists; otherwise <see langword="false"/>.</returns>
    bool ContainsVertex(TVertex vertex);

    /// <summary>
    /// Gets all outgoing edges for a vertex.
    /// </summary>
    /// <param name="vertex">The source vertex.</param>
    /// <returns>Outgoing edges. If the vertex is unknown, an empty sequence is returned.</returns>
    IEnumerable<TEdge> OutEdges(TVertex vertex);

    /// <summary>
    /// Gets all incoming edges for a vertex, in insertion order.
    /// </summary>
    /// <param name="vertex">The target vertex.</param>
    /// <returns>Incoming edges. If the vertex is unknown, an empty sequence is returned.</returns>
    /// <remarks>
    /// The default implementation scans <see cref="Edges"/>, which costs O(E) per call; the library's graphs
    /// override it with an index.
    /// </remarks>
    IEnumerable<TEdge> InEdges(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        var comparer = VertexComparer;
        return Edges.Where(edge => comparer.Equals(edge.Target, vertex));
    }
}
