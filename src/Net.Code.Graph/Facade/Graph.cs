using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph;

/// <summary>
/// Entry point for creating and working with graph instances.
/// </summary>
public static class Graph
{
    /// <summary>
    /// Creates an empty directed graph using the default <see cref="Edge{TVertex}"/> edge type.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new directed graph.</returns>
    public static DirectedAdjacencyGraph<TVertex, Edge<TVertex>> CreateDirected<TVertex>(
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull =>
        new(vertexComparer);

    /// <summary>
    /// Creates a directed graph from a sequence of default edges.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <param name="edges">Edges to add to the graph.</param>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new directed graph containing all edges.</returns>
    public static DirectedAdjacencyGraph<TVertex, Edge<TVertex>> CreateDirected<TVertex>(
        IEnumerable<Edge<TVertex>> edges,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull =>
        FromEdges(edges, vertexComparer);

    /// <summary>
    /// Creates an empty directed graph using a custom edge type.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new directed graph.</returns>
    public static DirectedAdjacencyGraph<TVertex, TEdge> CreateDirected<TVertex, TEdge>(
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        new(vertexComparer);

    /// <summary>
    /// Creates a directed graph from a sequence of custom edges.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="edges">Edges to add to the graph.</param>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new directed graph containing all edges.</returns>
    public static DirectedAdjacencyGraph<TVertex, TEdge> CreateDirected<TVertex, TEdge>(
        IEnumerable<TEdge> edges,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        FromEdges(edges, vertexComparer);

    /// <summary>
    /// Creates a directed graph from a sequence of edges.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="edges">Edges to add to the graph.</param>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new directed graph containing all edges.</returns>
    public static DirectedAdjacencyGraph<TVertex, TEdge> FromEdges<TVertex, TEdge>(
        IEnumerable<TEdge> edges,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(edges);

        var graph = CreateDirected<TVertex, TEdge>(vertexComparer);
        foreach (var edge in edges)
        {
            graph.AddEdge(edge);
        }

        return graph;
    }

    /// <summary>
    /// Creates a directed graph from a sequence of default edges.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <param name="edges">Edges to add to the graph.</param>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new directed graph containing all edges.</returns>
    public static DirectedAdjacencyGraph<TVertex, Edge<TVertex>> FromEdges<TVertex>(
        IEnumerable<Edge<TVertex>> edges,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull =>
        FromEdges<TVertex, Edge<TVertex>>(edges, vertexComparer);

    /// <summary>
    /// Creates a directed graph from a list of default edges.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <param name="edges">Edges to add to the graph.</param>
    /// <returns>A new directed graph containing all edges.</returns>
    public static DirectedAdjacencyGraph<TVertex, Edge<TVertex>> FromEdges<TVertex>(
        params Edge<TVertex>[] edges)
        where TVertex : notnull =>
        FromEdges<TVertex>(edges.AsEnumerable());

    /// <summary>
    /// Creates an empty undirected graph using the default <see cref="Edge{TVertex}"/> edge type.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new undirected graph.</returns>
    public static UndirectedGraph<TVertex, Edge<TVertex>> CreateUndirected<TVertex>(
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull =>
        new(vertexComparer);

    /// <summary>
    /// Creates an undirected graph from a sequence of default edges.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <param name="edges">Edges to add to the graph.</param>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new undirected graph containing all edges.</returns>
    public static UndirectedGraph<TVertex, Edge<TVertex>> CreateUndirected<TVertex>(
        IEnumerable<Edge<TVertex>> edges,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
    {
        ArgumentNullException.ThrowIfNull(edges);

        var graph = CreateUndirected<TVertex>(vertexComparer);
        foreach (var edge in edges)
        {
            graph.AddEdge(edge);
        }

        return graph;
    }

    /// <summary>
    /// Creates an empty undirected graph using a custom edge type.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new undirected graph.</returns>
    public static UndirectedGraph<TVertex, TEdge> CreateUndirected<TVertex, TEdge>(
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        new(vertexComparer);

    /// <summary>
    /// Creates an undirected graph from a sequence of custom edges.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="edges">Edges to add to the graph.</param>
    /// <param name="vertexComparer">Optional comparer used for vertex equality.</param>
    /// <returns>A new undirected graph containing all edges.</returns>
    public static UndirectedGraph<TVertex, TEdge> CreateUndirected<TVertex, TEdge>(
        IEnumerable<TEdge> edges,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(edges);

        var graph = CreateUndirected<TVertex, TEdge>(vertexComparer);
        foreach (var edge in edges)
        {
            graph.AddEdge(edge);
        }

        return graph;
    }
}
