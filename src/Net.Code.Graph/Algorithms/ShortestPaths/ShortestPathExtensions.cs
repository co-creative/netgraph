using System.Numerics;
using Net.Code.Graph.Algorithms;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Shortest-path algorithms for directed and undirected graphs.
/// </summary>
/// <remarks>
/// <para>
/// Costs are generic: the weight selector decides the cost type, so <c>e =&gt; e.Weight</c> on a <see cref="double"/>
/// property gives <see cref="double"/> distances and <c>e =&gt; 1</c> gives <see cref="int"/> distances. Integer costs
/// are exact and fast; additions are checked, so an overflow throws <see cref="OverflowException"/> instead of
/// silently producing a wrong path.
/// </para>
/// <para>
/// The weight selector is called while the search runs, only for edges the search examines, so searches that stop
/// early never pay for the rest of the graph. Equally short paths are resolved deterministically: vertices with
/// equal distance are settled in discovery order and edges are examined in insertion order.
/// </para>
/// </remarks>
public static class ShortestPathExtensions
{
    /// <summary>
    /// Finds a path with the fewest edges from <paramref name="source"/> to <paramref name="target"/>.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="target">The vertex to reach; must be in the graph.</param>
    /// <returns>The path (its <see cref="GraphPath{TVertex, TEdge, TCost}.Cost"/> is the number of edges), or <see langword="null"/> when there is none.</returns>
    public static GraphPath<TVertex, TEdge, int>? ShortestPath<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source, TVertex target)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        Unweighted(Topology<TVertex, TEdge>.Of(graph), source, target);

    /// <inheritdoc cref="ShortestPath{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, TVertex)"/>
    public static GraphPath<TVertex, TEdge, int>? ShortestPath<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex source, TVertex target)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        Unweighted(Topology<TVertex, TEdge>.Of(graph), source, target);

    /// <summary>
    /// Finds a cheapest path from <paramref name="source"/> to <paramref name="target"/> (Dijkstra, stopping at the target).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="target">The vertex to reach; must be in the graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite and non-negative.</param>
    /// <returns>The path, or <see langword="null"/> when there is none.</returns>
    public static GraphPath<TVertex, TEdge, TCost>? ShortestPath<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source, TVertex target, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        Weighted(Topology<TVertex, TEdge>.Of(graph), source, target, weight);

    /// <inheritdoc cref="ShortestPath{TVertex, TEdge, TCost}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, TVertex, Func{TEdge, TCost})"/>
    public static GraphPath<TVertex, TEdge, TCost>? ShortestPath<TVertex, TEdge, TCost>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex source, TVertex target, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        Weighted(Topology<TVertex, TEdge>.Of(graph), source, target, weight);

    /// <summary>
    /// Finds a cheapest path from <paramref name="source"/> to <paramref name="target"/> with bidirectional Dijkstra:
    /// one search grows from the source, another from the target, and the search stops when they meet.
    /// </summary>
    /// <remarks>
    /// The path costs the same as the one <see cref="ShortestPath{TVertex, TEdge, TCost}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, TVertex, Func{TEdge, TCost})"/>
    /// returns, but when several paths cost the same, the two methods may choose different ones. The choice is
    /// deterministic: the search advances the side with the smaller tentative distance (the forward side on a tie) and
    /// keeps the first connection found at the final cost. On a directed graph the backward search follows edges
    /// against their direction. When the target is far from the source, the two searches together usually settle
    /// fewer vertices than one search from the source, at the price of a second set of distance arrays.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="target">The vertex to reach; must be in the graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite and non-negative.</param>
    /// <returns>The path, or <see langword="null"/> when there is none.</returns>
    /// <exception cref="ArgumentException"><paramref name="source"/> or <paramref name="target"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An examined edge has a negative or non-finite weight.</exception>
    public static GraphPath<TVertex, TEdge, TCost>? BidirectionalShortestPath<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source, TVertex target, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        Bidirectional(Topology<TVertex, TEdge>.Of(graph), source, target, weight);

    /// <inheritdoc cref="BidirectionalShortestPath{TVertex, TEdge, TCost}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, TVertex, Func{TEdge, TCost})"/>
    public static GraphPath<TVertex, TEdge, TCost>? BidirectionalShortestPath<TVertex, TEdge, TCost>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex source, TVertex target, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        Bidirectional(Topology<TVertex, TEdge>.Of(graph), source, target, weight);

    /// <summary>
    /// Finds up to <paramref name="k"/> loopless paths with the fewest edges from <paramref name="source"/> to
    /// <paramref name="target"/>, shortest first (Yen's algorithm with every edge costing 1).
    /// </summary>
    /// <remarks>
    /// Paths are told apart by their edges, so two parallel edges give two paths through the same vertices. When
    /// fewer than <paramref name="k"/> loopless paths exist, all of them are returned.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="target">The vertex to reach; must be in the graph.</param>
    /// <param name="k">The largest number of paths to return; must be positive.</param>
    /// <param name="cancellationToken">Checked before each spur search.</param>
    /// <returns>The paths in order of non-decreasing hop count; empty when <paramref name="target"/> cannot be reached.</returns>
    /// <exception cref="ArgumentException"><paramref name="source"/> or <paramref name="target"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is zero or negative.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static IReadOnlyList<GraphPath<TVertex, TEdge, int>> KShortestPaths<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source, TVertex target, int k, CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        UnweightedYen(Topology<TVertex, TEdge>.Of(graph), source, target, k, cancellationToken);

    /// <inheritdoc cref="KShortestPaths{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, TVertex, int, CancellationToken)"/>
    public static IReadOnlyList<GraphPath<TVertex, TEdge, int>> KShortestPaths<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex source, TVertex target, int k, CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        UnweightedYen(Topology<TVertex, TEdge>.Of(graph), source, target, k, cancellationToken);

    /// <summary>
    /// Finds up to <paramref name="k"/> cheapest loopless paths from <paramref name="source"/> to
    /// <paramref name="target"/>, cheapest first (Yen's algorithm), in O(k · V · (V + E) log V).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first path is the one <see cref="ShortestPath{TVertex, TEdge, TCost}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, TVertex, Func{TEdge, TCost})"/>
    /// returns. Each further path is the cheapest loopless path not yet returned. Paths are told apart by their edges,
    /// so two parallel edges give two paths through the same vertices. When fewer than <paramref name="k"/> loopless
    /// paths exist, all of them are returned.
    /// </para>
    /// <para>
    /// Ties are deterministic: among paths of equal cost, the one the algorithm found first comes first. The weight
    /// selector is called at most once per edge.
    /// </para>
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="target">The vertex to reach; must be in the graph.</param>
    /// <param name="k">The largest number of paths to return; must be positive.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite and non-negative.</param>
    /// <param name="cancellationToken">Checked before each spur search.</param>
    /// <returns>The paths in order of non-decreasing cost; empty when <paramref name="target"/> cannot be reached.</returns>
    /// <exception cref="ArgumentException"><paramref name="source"/> or <paramref name="target"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is zero or negative, or an examined edge has a negative or non-finite weight.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static IReadOnlyList<GraphPath<TVertex, TEdge, TCost>> KShortestPaths<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        TVertex target,
        int k,
        Func<TEdge, TCost> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        WeightedYen(Topology<TVertex, TEdge>.Of(graph), source, target, k, weight, cancellationToken);

    /// <inheritdoc cref="KShortestPaths{TVertex, TEdge, TCost}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, TVertex, int, Func{TEdge, TCost}, CancellationToken)"/>
    public static IReadOnlyList<GraphPath<TVertex, TEdge, TCost>> KShortestPaths<TVertex, TEdge, TCost>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        TVertex target,
        int k,
        Func<TEdge, TCost> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        WeightedYen(Topology<TVertex, TEdge>.Of(graph), source, target, k, weight, cancellationToken);

    /// <summary>
    /// Computes paths with the fewest edges from <paramref name="source"/> to every reachable vertex (breadth-first).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <returns>Hop counts and paths to every reachable vertex.</returns>
    public static ShortestPathResult<TVertex, TEdge, int> ShortestPaths<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        UnweightedTree(Topology<TVertex, TEdge>.Of(graph), source);

    /// <inheritdoc cref="ShortestPaths{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex)"/>
    public static ShortestPathResult<TVertex, TEdge, int> ShortestPaths<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex source)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        UnweightedTree(Topology<TVertex, TEdge>.Of(graph), source);

    /// <summary>
    /// Computes cheapest paths from <paramref name="source"/> to every reachable vertex. Same as <c>Dijkstra</c>.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite and non-negative.</param>
    /// <returns>Distances and paths to every reachable vertex.</returns>
    public static ShortestPathResult<TVertex, TEdge, TCost> ShortestPaths<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        Search(Topology<TVertex, TEdge>.Of(graph), source, weight, goal: default, hasGoal: false, heuristic: null);

    /// <inheritdoc cref="ShortestPaths{TVertex, TEdge, TCost}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, Func{TEdge, TCost})"/>
    public static ShortestPathResult<TVertex, TEdge, TCost> ShortestPaths<TVertex, TEdge, TCost>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex source, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        Search(Topology<TVertex, TEdge>.Of(graph), source, weight, goal: default, hasGoal: false, heuristic: null);

    /// <summary>
    /// Dijkstra's algorithm: cheapest paths from <paramref name="source"/> to every reachable vertex, in O((V + E) log V).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite and non-negative.</param>
    /// <returns>Distances and paths to every reachable vertex.</returns>
    /// <exception cref="ArgumentException"><paramref name="source"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An examined edge has a negative or non-finite weight.</exception>
    public static ShortestPathResult<TVertex, TEdge, TCost> Dijkstra<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        Search(Topology<TVertex, TEdge>.Of(graph), source, weight, goal: default, hasGoal: false, heuristic: null);

    /// <inheritdoc cref="Dijkstra{TVertex, TEdge, TCost}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, Func{TEdge, TCost})"/>
    public static ShortestPathResult<TVertex, TEdge, TCost> Dijkstra<TVertex, TEdge, TCost>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex source, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost> =>
        Search(Topology<TVertex, TEdge>.Of(graph), source, weight, goal: default, hasGoal: false, heuristic: null);

    /// <summary>
    /// A* search: Dijkstra guided by a heuristic, stopping when <paramref name="goal"/> is settled.
    /// </summary>
    /// <remarks>
    /// The result is optimal when the heuristic is consistent: never more than the true remaining cost, and
    /// <c>h(u) &lt;= weight(u, v) + h(v)</c> for every edge. Only vertices settled before the goal are reported.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="goal">The vertex to reach; must be in the graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite and non-negative.</param>
    /// <param name="heuristic">Estimates the remaining cost from a vertex to <paramref name="goal"/>.</param>
    /// <returns>Distances and paths to the settled vertices, including <paramref name="goal"/> when reachable.</returns>
    public static ShortestPathResult<TVertex, TEdge, TCost> AStar<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        TVertex goal,
        Func<TEdge, TCost> weight,
        Func<TVertex, TCost> heuristic)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(heuristic);
        return Search(Topology<TVertex, TEdge>.Of(graph), source, weight, goal, hasGoal: true, heuristic);
    }

    /// <inheritdoc cref="AStar{TVertex, TEdge, TCost}(IReadOnlyDirectedGraph{TVertex, TEdge}, TVertex, TVertex, Func{TEdge, TCost}, Func{TVertex, TCost})"/>
    public static ShortestPathResult<TVertex, TEdge, TCost> AStar<TVertex, TEdge, TCost>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        TVertex goal,
        Func<TEdge, TCost> weight,
        Func<TVertex, TCost> heuristic)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(heuristic);
        return Search(Topology<TVertex, TEdge>.Of(graph), source, weight, goal, hasGoal: true, heuristic);
    }

    /// <summary>
    /// Bellman-Ford: shortest paths from <paramref name="source"/> with negative edge weights allowed, and
    /// detection of negative cycles reachable from the source, in O(V * E).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite, may be negative.</param>
    /// <returns>Distances, paths and negative-cycle information.</returns>
    public static BellmanFordResult<TVertex, TEdge, TCost> BellmanFord<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        ArgumentNullException.ThrowIfNull(weight);
        var tree = ShortestPathCore.BellmanFord(topology, s, weight, out var cycle, out var negativeCycle);
        var paths = new ShortestPathResult<TVertex, TEdge, TCost>(topology, s, tree.Cost, tree.ParentEdge, tree.Final);
        return new BellmanFordResult<TVertex, TEdge, TCost>(
            paths, StructureCore.ToVertices(topology, [.. cycle], cycle.Count), EdgesOf(topology, negativeCycle));
    }

    /// <summary>
    /// Shortest paths from <paramref name="source"/> in a directed acyclic graph, in O(V + E); negative weights allowed.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph; must be acyclic.</param>
    /// <param name="source">The start vertex; must be in the graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite, may be negative.</param>
    /// <returns>Distances and paths to every reachable vertex.</returns>
    /// <exception cref="InvalidOperationException">The graph has a cycle.</exception>
    public static ShortestPathResult<TVertex, TEdge, TCost> DagShortestPaths<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex source, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        ArgumentNullException.ThrowIfNull(weight);
        var tree = ShortestPathCore.Dag(topology, s, weight);
        return new ShortestPathResult<TVertex, TEdge, TCost>(topology, s, tree.Cost, tree.ParentEdge, tree.Final);
    }

    /// <summary>
    /// Floyd-Warshall: shortest paths between all pairs of vertices in O(V³) time and O(V²) memory; negative weights
    /// allowed, negative cycles reported.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite, may be negative. Called once per edge, before the search.</param>
    /// <param name="cancellationToken">Cancels the search between rounds.</param>
    /// <returns>All-pairs distances and paths.</returns>
    /// <remarks>On graphs of about a hundred vertices and more, the rows of each round are relaxed in parallel; the result is the same as a sequential run.</remarks>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static AllPairsShortestPathResult<TVertex, TEdge, TCost> FloydWarshall<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, Func<TEdge, TCost> weight, CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        ArgumentNullException.ThrowIfNull(weight);
        return ShortestPathCore.FloydWarshall(topology, weight, cancellationToken);
    }

    /// <summary>
    /// Johnson's algorithm: shortest paths between all pairs of vertices in O(V * E log V), efficient on sparse graphs;
    /// negative weights allowed.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The cost type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the cost of an edge; must be finite, may be negative. Called once per edge, before the search.</param>
    /// <param name="cancellationToken">Cancels the search between source vertices.</param>
    /// <returns>All-pairs distances and paths.</returns>
    /// <remarks>On graphs of about a hundred vertices and more, the searches from different sources run in parallel; the result is the same as a sequential run.</remarks>
    /// <exception cref="InvalidOperationException">The graph has a negative cycle.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static AllPairsShortestPathResult<TVertex, TEdge, TCost> Johnson<TVertex, TEdge, TCost>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, Func<TEdge, TCost> weight, CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        ArgumentNullException.ThrowIfNull(weight);
        return ShortestPathCore.Johnson(topology, weight, cancellationToken);
    }

    private static TEdge[] EdgesOf<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int[] edgeIds)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var edges = new TEdge[edgeIds.Length];
        for (var i = 0; i < edges.Length; i++)
        {
            edges[i] = topology.Edges[edgeIds[i]];
        }

        return edges;
    }

    private static ShortestPathResult<TVertex, TEdge, TCost> Search<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology,
        TVertex source,
        Func<TEdge, TCost> weight,
        TVertex? goal,
        bool hasGoal,
        Func<TVertex, TCost>? heuristic)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        var g = hasGoal ? topology.GetRequiredId(goal!, nameof(goal), "goal vertex") : -1;
        ArgumentNullException.ThrowIfNull(weight);
        var tree = ShortestPathCore.Dijkstra<TVertex, TEdge, TCost, SelectorWeights<TEdge, TCost>>(topology, s, new SelectorWeights<TEdge, TCost>(topology.Edges, weight), g, heuristic);
        return new ShortestPathResult<TVertex, TEdge, TCost>(topology, s, tree.Cost, tree.ParentEdge, tree.Final);
    }

    private static GraphPath<TVertex, TEdge, TCost>? Weighted<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, TVertex source, TVertex target, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        var t = topology.GetRequiredId(target, nameof(target), "target vertex");
        ArgumentNullException.ThrowIfNull(weight);
        var tree = ShortestPathCore.Dijkstra<TVertex, TEdge, TCost, SelectorWeights<TEdge, TCost>>(topology, s, new SelectorWeights<TEdge, TCost>(topology.Edges, weight), t, heuristic: null);
        return tree.Found < 0 ? null : PathBuilder.Build(topology, s, t, tree.ParentEdge, tree.Cost[t]);
    }

    private static GraphPath<TVertex, TEdge, TCost>? Bidirectional<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, TVertex source, TVertex target, Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        var t = topology.GetRequiredId(target, nameof(target), "target vertex");
        ArgumentNullException.ThrowIfNull(weight);
        return ShortestPathCore.Bidirectional<TVertex, TEdge, TCost, SelectorWeights<TEdge, TCost>>(topology, s, t, new SelectorWeights<TEdge, TCost>(topology.Edges, weight));
    }

    private static IReadOnlyList<GraphPath<TVertex, TEdge, TCost>> WeightedYen<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, TVertex source, TVertex target, int k, Func<TEdge, TCost> weight, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        var t = topology.GetRequiredId(target, nameof(target), "target vertex");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(k);
        ArgumentNullException.ThrowIfNull(weight);
        var weights = new CachedWeights<TEdge, TCost>(topology.Edges, weight, topology.EdgeCount);
        return ReadOnlyResults.List(KShortestPathsCore.Yen<TVertex, TEdge, TCost, CachedWeights<TEdge, TCost>>(topology, s, t, k, weights, cancellationToken));
    }

    private static IReadOnlyList<GraphPath<TVertex, TEdge, int>> UnweightedYen<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, TVertex source, TVertex target, int k, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        var t = topology.GetRequiredId(target, nameof(target), "target vertex");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(k);
        return ReadOnlyResults.List(KShortestPathsCore.Yen<TVertex, TEdge, int, UnitWeights>(topology, s, t, k, default, cancellationToken));
    }

    private static GraphPath<TVertex, TEdge, int>? Unweighted<TVertex, TEdge>(Topology<TVertex, TEdge> topology, TVertex source, TVertex target)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        var t = topology.GetRequiredId(target, nameof(target), "target vertex");
        var tree = ShortestPathCore.BreadthFirst(topology, s, t);
        return tree.Found < 0 ? null : PathBuilder.Build(topology, s, t, tree.ParentEdge, tree.Cost[t]);
    }

    private static ShortestPathResult<TVertex, TEdge, int> UnweightedTree<TVertex, TEdge>(Topology<TVertex, TEdge> topology, TVertex source)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        var tree = ShortestPathCore.BreadthFirst(topology, s, target: -1);
        return new ShortestPathResult<TVertex, TEdge, int>(topology, s, tree.Cost, tree.ParentEdge, tree.Final);
    }
}
