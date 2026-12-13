namespace Net.Code.Graph;

/// <summary>
/// Creates <see cref="IncrementalConnectedComponents{TVertex}"/> from a graph.
/// </summary>
public static class IncrementalConnectedComponentsExtensions
{
    /// <summary>
    /// Creates incremental connected components that start from the vertices and edges of a directed graph, with its
    /// vertex comparer. Edges are taken as undirected, so the components are the weakly connected ones. Runs in
    /// O((V + E) · α(V)).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>A new structure that later edges can be added to; it does not follow changes to the graph.</returns>
    public static IncrementalConnectedComponents<TVertex> IncrementalConnectedComponents<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Create(graph.VertexComparer, graph.Vertices, graph.Edges);
    }

    /// <summary>
    /// Creates incremental connected components that start from the vertices and edges of an undirected graph, with
    /// its vertex comparer. Runs in O((V + E) · α(V)).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>A new structure that later edges can be added to; it does not follow changes to the graph.</returns>
    public static IncrementalConnectedComponents<TVertex> IncrementalConnectedComponents<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Create(graph.VertexComparer, graph.Vertices, graph.Edges);
    }

    private static IncrementalConnectedComponents<TVertex> Create<TVertex, TEdge>(
        IEqualityComparer<TVertex> comparer, IEnumerable<TVertex> vertices, IEnumerable<TEdge> edges)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var components = new IncrementalConnectedComponents<TVertex>(comparer);
        foreach (var vertex in vertices)
        {
            components.AddVertex(vertex);
        }

        foreach (var edge in edges)
        {
            components.AddEdge(edge.Source, edge.Target);
        }

        return components;
    }
}
