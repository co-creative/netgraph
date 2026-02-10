using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Traversal;

namespace Net.Code.Graph;

/// <summary>
/// Traversal algorithms for a graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class TraversalAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _graph;

    internal TraversalAlgorithmsFacade(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Runs breadth-first traversal from a start vertex.
    /// </summary>
    /// <param name="startVertex">The start vertex.</param>
    /// <returns>Traversal result.</returns>
    public BreadthFirstTraversalResult<TVertex> BreadthFirst(TVertex startVertex) =>
        _graph.BreadthFirst(startVertex);

    /// <summary>
    /// Runs breadth-first traversal from a start vertex with options.
    /// </summary>
    /// <param name="startVertex">The start vertex.</param>
    /// <param name="options">Traversal options.</param>
    /// <returns>Traversal result.</returns>
    public BreadthFirstTraversalResult<TVertex> BreadthFirst(
        TVertex startVertex,
        TraversalOptions<TVertex>? options) =>
        _graph.BreadthFirst(startVertex, options);

    /// <summary>
    /// Runs depth-first traversal from a start vertex.
    /// </summary>
    /// <param name="startVertex">The start vertex.</param>
    /// <returns>Traversal result.</returns>
    public DepthFirstTraversalResult<TVertex> DepthFirst(TVertex startVertex) =>
        _graph.DepthFirst(startVertex);

    /// <summary>
    /// Runs depth-first traversal from a start vertex with options.
    /// </summary>
    /// <param name="startVertex">The start vertex.</param>
    /// <param name="options">Traversal options.</param>
    /// <returns>Traversal result.</returns>
    public DepthFirstTraversalResult<TVertex> DepthFirst(
        TVertex startVertex,
        TraversalOptions<TVertex>? options) =>
        _graph.DepthFirst(startVertex, options);
}
