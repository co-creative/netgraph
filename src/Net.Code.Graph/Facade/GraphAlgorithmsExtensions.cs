using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph;

/// <summary>
/// Extension methods to access grouped algorithm APIs.
/// </summary>
public static class GraphAlgorithmsExtensions
{
    /// <summary>
    /// Gets algorithm entry points for a graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Algorithm facade object.</returns>
    public static GraphAlgorithmsFacade<TVertex, TEdge> Algorithms<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return new GraphAlgorithmsFacade<TVertex, TEdge>(graph);
    }

    /// <summary>
    /// Gets algorithm entry points for an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Algorithm facade object.</returns>
    public static UndirectedGraphAlgorithmsFacade<TVertex, TEdge> Algorithms<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return new UndirectedGraphAlgorithmsFacade<TVertex, TEdge>(graph);
    }
}
