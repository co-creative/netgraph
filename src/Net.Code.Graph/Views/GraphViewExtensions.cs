namespace Net.Code.Graph;

/// <summary>
/// Read-only views of a graph: reversed, read as undirected, or restricted to the vertices and edges that match.
/// </summary>
/// <remarks>
/// A view does not copy the graph. It follows later changes to the graph, and every algorithm runs on it as on any
/// other graph, so <c>graph.Reversed().BreadthFirst(v)</c> walks the edges backwards and
/// <c>graph.Subgraph(edgePredicate: e =&gt; e.Open).ShortestPath(a, b)</c> routes around closed edges.
/// </remarks>
public static class GraphViewExtensions
{
    /// <summary>
    /// Returns a view of a directed graph with every edge reversed. The view shares the graph's adjacency index.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>A view whose edges are <see cref="ReversedEdge{TVertex, TEdge}"/> values.</returns>
    public static ReversedGraphView<TVertex, TEdge> Reversed<TVertex, TEdge>(this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return new ReversedGraphView<TVertex, TEdge>(graph);
    }

    /// <summary>
    /// Returns a view of a directed graph as an undirected graph, in which every edge joins its endpoints both ways.
    /// The view shares the graph's adjacency index.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>An undirected view with the same vertices and edges.</returns>
    public static UndirectedGraphView<TVertex, TEdge> AsUndirected<TVertex, TEdge>(this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return new UndirectedGraphView<TVertex, TEdge>(graph);
    }

    /// <summary>
    /// Returns a view of the vertices and edges of a directed graph that match the predicates. An edge is in the view
    /// when it matches <paramref name="edgePredicate"/> and both of its endpoints match <paramref name="vertexPredicate"/>.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexPredicate">Keeps a vertex when it returns <see langword="true"/>; <see langword="null"/> keeps every vertex.</param>
    /// <param name="edgePredicate">Keeps an edge when it returns <see langword="true"/>; <see langword="null"/> keeps every edge between kept vertices.</param>
    /// <returns>The subgraph view.</returns>
    public static DirectedSubgraphView<TVertex, TEdge> Subgraph<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Predicate<TVertex>? vertexPredicate = null,
        Predicate<TEdge>? edgePredicate = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return new DirectedSubgraphView<TVertex, TEdge>(graph, vertexPredicate, edgePredicate);
    }

    /// <summary>
    /// Returns the subgraph induced by a set of vertices: those vertices and every edge between two of them.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertices">The vertices to keep; vertices that are not in the graph are ignored.</param>
    /// <returns>The subgraph view.</returns>
    public static DirectedSubgraphView<TVertex, TEdge> Subgraph<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, IEnumerable<TVertex> vertices)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertices);
        var keep = new HashSet<TVertex>(vertices, graph.VertexComparer);
        return new DirectedSubgraphView<TVertex, TEdge>(graph, keep.Contains, edgePredicate: null);
    }

    /// <summary>
    /// Returns a view of the vertices and edges of an undirected graph that match the predicates. An edge is in the view
    /// when it matches <paramref name="edgePredicate"/> and both of its endpoints match <paramref name="vertexPredicate"/>.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexPredicate">Keeps a vertex when it returns <see langword="true"/>; <see langword="null"/> keeps every vertex.</param>
    /// <param name="edgePredicate">Keeps an edge when it returns <see langword="true"/>; <see langword="null"/> keeps every edge between kept vertices.</param>
    /// <returns>The subgraph view.</returns>
    public static UndirectedSubgraphView<TVertex, TEdge> Subgraph<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Predicate<TVertex>? vertexPredicate = null,
        Predicate<TEdge>? edgePredicate = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return new UndirectedSubgraphView<TVertex, TEdge>(graph, vertexPredicate, edgePredicate);
    }

    /// <summary>
    /// Returns the subgraph induced by a set of vertices: those vertices and every edge between two of them.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertices">The vertices to keep; vertices that are not in the graph are ignored.</param>
    /// <returns>The subgraph view.</returns>
    public static UndirectedSubgraphView<TVertex, TEdge> Subgraph<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, IEnumerable<TVertex> vertices)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertices);
        var keep = new HashSet<TVertex>(vertices, graph.VertexComparer);
        return new UndirectedSubgraphView<TVertex, TEdge>(graph, keep.Contains, edgePredicate: null);
    }
}
