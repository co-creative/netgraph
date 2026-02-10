using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph;

/// <summary>
/// Shortest path algorithms for a graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class ShortestPathAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _graph;

    internal ShortestPathAlgorithmsFacade(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Runs Dijkstra shortest path from a source vertex.
    /// </summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>Shortest path result.</returns>
    public ShortestPathResult<TVertex> Dijkstra(
        TVertex source,
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.Dijkstra(source, weightSelector, options);

    /// <summary>
    /// Runs A* shortest path from source to goal.
    /// </summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="goal">Goal vertex.</param>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="heuristicSelector">Heuristic selector.</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>Shortest path result.</returns>
    public ShortestPathResult<TVertex> AStar(
        TVertex source,
        TVertex goal,
        Func<TEdge, double> weightSelector,
        Func<TVertex, double> heuristicSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.AStar(source, goal, weightSelector, heuristicSelector, options);

    /// <summary>
    /// Runs Bellman-Ford shortest path from a source vertex.
    /// </summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>Bellman-Ford result.</returns>
    public BellmanFordResult<TVertex> BellmanFord(
        TVertex source,
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.BellmanFord(source, weightSelector, options);

    /// <summary>
    /// Runs single-source shortest paths on a directed acyclic graph.
    /// </summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>Shortest path result.</returns>
    public ShortestPathResult<TVertex> DagShortestPaths(
        TVertex source,
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.DagShortestPaths(source, weightSelector, options);

    /// <summary>
    /// Runs Floyd-Warshall all-pairs shortest paths.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>All-pairs shortest-path result.</returns>
    public AllPairsShortestPathResult<TVertex> FloydWarshall(
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.FloydWarshall(weightSelector, options);

    /// <summary>
    /// Runs Johnson all-pairs shortest paths.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>All-pairs shortest-path result.</returns>
    public AllPairsShortestPathResult<TVertex> Johnson(
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.Johnson(weightSelector, options);
}
