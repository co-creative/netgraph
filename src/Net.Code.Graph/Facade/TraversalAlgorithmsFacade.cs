using Net.Code.Graph.Algorithms.RandomWalks;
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
    /// Runs depth-first traversal from a start vertex.
    /// </summary>
    /// <param name="startVertex">The start vertex.</param>
    /// <returns>Traversal result.</returns>
    public DepthFirstTraversalResult<TVertex> DepthFirst(TVertex startVertex) =>
        _graph.DepthFirst(startVertex);

    /// <summary>
    /// Walks the graph at random along its edges, each outgoing edge equally likely.
    /// </summary>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    public RandomWalkResult<TVertex, TEdge> RandomWalk(TVertex start, int steps, int? seed = null) =>
        _graph.RandomWalk(start, steps, seed);

    /// <summary>
    /// Walks the graph at random along its edges, each outgoing edge with a probability proportional to its weight.
    /// </summary>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative).</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    public RandomWalkResult<TVertex, TEdge> RandomWalk(TVertex start, int steps, Func<TEdge, double> weight, int? seed = null) =>
        _graph.RandomWalk(start, steps, weight, seed);

    /// <summary>
    /// Walks the graph at random, and makes an edge less likely every time it is taken.
    /// </summary>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="factor">What the weight of an edge is multiplied by when the walk takes it, from 0 to 1.</param>
    /// <param name="weight">Gets the weight of an edge before the walk; every edge weighs 1 when left out.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    public RandomWalkResult<TVertex, TEdge> VanishingRandomWalk(TVertex start, int steps, double factor, Func<TEdge, double>? weight = null, int? seed = null) =>
        _graph.VanishingRandomWalk(start, steps, factor, weight, seed);

    /// <summary>
    /// Walks the graph without chance: every vertex sends the walk along its outgoing edges in turn.
    /// </summary>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    public RandomWalkResult<TVertex, TEdge> RoundRobinWalk(TVertex start, int steps) =>
        _graph.RoundRobinWalk(start, steps);
}
