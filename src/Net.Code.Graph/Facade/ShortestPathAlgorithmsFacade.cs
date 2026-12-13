using System.Numerics;
using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph;

/// <summary>
/// Shortest path algorithms for a graph instance. See <see cref="ShortestPathExtensions"/> for details.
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

    /// <summary>Finds a path with the fewest edges from source to target.</summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="target">Target vertex.</param>
    /// <returns>The path, or <see langword="null"/> when there is none.</returns>
    public GraphPath<TVertex, TEdge, int>? Between(TVertex source, TVertex target) =>
        _graph.ShortestPath(source, target);

    /// <summary>Finds a cheapest path from source to target.</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="source">Source vertex.</param>
    /// <param name="target">Target vertex.</param>
    /// <param name="weight">Edge weight selector.</param>
    /// <returns>The path, or <see langword="null"/> when there is none.</returns>
    public GraphPath<TVertex, TEdge, TCost>? Between<TCost>(TVertex source, TVertex target, Func<TEdge, TCost> weight)
        where TCost : struct, INumber<TCost> =>
        _graph.ShortestPath(source, target, weight);

    /// <summary>Finds a cheapest path from source to target by searching from both ends.</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="source">Source vertex.</param>
    /// <param name="target">Target vertex.</param>
    /// <param name="weight">Edge weight selector.</param>
    /// <returns>The path, or <see langword="null"/> when there is none.</returns>
    public GraphPath<TVertex, TEdge, TCost>? BidirectionalShortestPath<TCost>(TVertex source, TVertex target, Func<TEdge, TCost> weight)
        where TCost : struct, INumber<TCost> =>
        _graph.BidirectionalShortestPath(source, target, weight);

    /// <summary>Finds up to <paramref name="k"/> loopless paths with the fewest edges from source to target, shortest first.</summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="target">Target vertex.</param>
    /// <param name="k">The largest number of paths to return.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The paths, shortest first.</returns>
    public IReadOnlyList<GraphPath<TVertex, TEdge, int>> KShortestPaths(TVertex source, TVertex target, int k, CancellationToken cancellationToken = default) =>
        _graph.KShortestPaths(source, target, k, cancellationToken);

    /// <summary>Finds up to <paramref name="k"/> cheapest loopless paths from source to target, cheapest first (Yen).</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="source">Source vertex.</param>
    /// <param name="target">Target vertex.</param>
    /// <param name="k">The largest number of paths to return.</param>
    /// <param name="weight">Edge weight selector.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The paths, cheapest first.</returns>
    public IReadOnlyList<GraphPath<TVertex, TEdge, TCost>> KShortestPaths<TCost>(
        TVertex source,
        TVertex target,
        int k,
        Func<TEdge, TCost> weight,
        CancellationToken cancellationToken = default)
        where TCost : struct, INumber<TCost> =>
        _graph.KShortestPaths(source, target, k, weight, cancellationToken);

    /// <summary>Runs Dijkstra shortest path from a source vertex.</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="source">Source vertex.</param>
    /// <param name="weight">Edge weight selector.</param>
    /// <returns>Shortest path result.</returns>
    public ShortestPathResult<TVertex, TEdge, TCost> Dijkstra<TCost>(TVertex source, Func<TEdge, TCost> weight)
        where TCost : struct, INumber<TCost> =>
        _graph.Dijkstra(source, weight);

    /// <summary>Runs A* shortest path from source to goal.</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="source">Source vertex.</param>
    /// <param name="goal">Goal vertex.</param>
    /// <param name="weight">Edge weight selector.</param>
    /// <param name="heuristic">Heuristic selector.</param>
    /// <returns>Shortest path result.</returns>
    public ShortestPathResult<TVertex, TEdge, TCost> AStar<TCost>(
        TVertex source,
        TVertex goal,
        Func<TEdge, TCost> weight,
        Func<TVertex, TCost> heuristic)
        where TCost : struct, INumber<TCost> =>
        _graph.AStar(source, goal, weight, heuristic);

    /// <summary>Runs Bellman-Ford shortest path from a source vertex.</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="source">Source vertex.</param>
    /// <param name="weight">Edge weight selector.</param>
    /// <returns>Bellman-Ford result.</returns>
    public BellmanFordResult<TVertex, TEdge, TCost> BellmanFord<TCost>(TVertex source, Func<TEdge, TCost> weight)
        where TCost : struct, INumber<TCost> =>
        _graph.BellmanFord(source, weight);

    /// <summary>Runs single-source shortest paths on a directed acyclic graph.</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="source">Source vertex.</param>
    /// <param name="weight">Edge weight selector.</param>
    /// <returns>Shortest path result.</returns>
    public ShortestPathResult<TVertex, TEdge, TCost> DagShortestPaths<TCost>(TVertex source, Func<TEdge, TCost> weight)
        where TCost : struct, INumber<TCost> =>
        _graph.DagShortestPaths(source, weight);

    /// <summary>Runs Floyd-Warshall all-pairs shortest paths.</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="weight">Edge weight selector.</param>
    /// <param name="cancellationToken">Cancels the computation.</param>
    /// <returns>All-pairs shortest-path result.</returns>
    public AllPairsShortestPathResult<TVertex, TEdge, TCost> FloydWarshall<TCost>(Func<TEdge, TCost> weight, CancellationToken cancellationToken = default)
        where TCost : struct, INumber<TCost> =>
        _graph.FloydWarshall(weight, cancellationToken);

    /// <summary>Runs Johnson all-pairs shortest paths.</summary>
    /// <typeparam name="TCost">The cost type.</typeparam>
    /// <param name="weight">Edge weight selector.</param>
    /// <param name="cancellationToken">Cancels the computation.</param>
    /// <returns>All-pairs shortest-path result.</returns>
    public AllPairsShortestPathResult<TVertex, TEdge, TCost> Johnson<TCost>(Func<TEdge, TCost> weight, CancellationToken cancellationToken = default)
        where TCost : struct, INumber<TCost> =>
        _graph.Johnson(weight, cancellationToken);
}
