using Net.Code.Graph.Algorithms.RandomWalks;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Walks that remember where they have been: one that avoids the edges it has taken, and one that takes the edges of
/// every vertex in turn.
/// </summary>
/// <remarks>
/// Both choose among the same edges as <see cref="RandomWalkExtensions"/>, and stop early at a vertex with nothing to
/// choose. <c>VanishingRandomWalk</c> multiplies the weight of an edge by a factor when it is taken, so that the walk
/// spreads over the graph faster; it takes O(V + E) to prepare and O(d) per step, where <c>d</c> is the degree of the
/// current vertex. <c>RoundRobinWalk</c>, also known as a rotor-router walk, takes the edges of a vertex in insertion
/// order, one per visit, and starts over after the last; it takes O(V) to prepare and O(1) per step, and visits every
/// vertex of a connected undirected graph if it gets enough steps.
/// </remarks>
public static class WalkRuleExtensions
{
    /// <summary>
    /// Walks a directed graph at random, and makes an edge less likely every time it is taken.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="factor">What the weight of an edge is multiplied by when the walk takes it, from 0 (never again) to 1 (no change).</param>
    /// <param name="weight">Gets the weight of an edge before the walk (finite, non-negative), called once per edge; every edge weighs 1 when left out.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative, <paramref name="factor"/> is not between 0 and 1, or a weight is negative or not finite.</exception>
    public static RandomWalkResult<TVertex, TEdge> VanishingRandomWalk<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex start, int steps, double factor, Func<TEdge, double>? weight = null, int? seed = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Vanishing(Topology<TVertex, TEdge>.Of(graph), start, steps, factor, weight, seed);
    }

    /// <summary>
    /// Walks a directed graph without chance: every vertex sends the walk along its outgoing edges in turn.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative.</exception>
    public static RandomWalkResult<TVertex, TEdge> RoundRobinWalk<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex start, int steps)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return RoundRobin(Topology<TVertex, TEdge>.Of(graph), start, steps);
    }

    /// <summary>
    /// Walks an undirected graph at random, and makes an edge less likely every time it is taken.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="factor">What the weight of an edge is multiplied by when the walk takes it, from 0 (never again) to 1 (no change).</param>
    /// <param name="weight">Gets the weight of an edge before the walk (finite, non-negative), called once per edge; every edge weighs 1 when left out.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative, <paramref name="factor"/> is not between 0 and 1, or a weight is negative or not finite.</exception>
    public static RandomWalkResult<TVertex, TEdge> VanishingRandomWalk<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex start, int steps, double factor, Func<TEdge, double>? weight = null, int? seed = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Vanishing(Topology<TVertex, TEdge>.Of(graph), start, steps, factor, weight, seed);
    }

    /// <summary>
    /// Walks an undirected graph without chance: every vertex sends the walk along its edges in turn.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative.</exception>
    public static RandomWalkResult<TVertex, TEdge> RoundRobinWalk<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex start, int steps)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return RoundRobin(Topology<TVertex, TEdge>.Of(graph), start, steps);
    }

    private static RandomWalkResult<TVertex, TEdge> Vanishing<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, TVertex start, int steps, double factor, Func<TEdge, double>? weight, int? seed)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var at = topology.GetRequiredId(start, nameof(start));
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        if (!(factor is >= 0 and <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(factor), factor, "The factor must be between 0 and 1.");
        }

        var weights = RandomWalkCore.EdgeWeights(topology, weight ?? (static _ => 1d));
        var random = seed is { } value ? new Random(value) : new Random();
        return Walk(topology, at, steps, vertex =>
        {
            int from = topology.Offsets[vertex], to = topology.Offsets[vertex + 1];
            var total = 0d;
            for (var slot = from; slot < to; slot++)
            {
                total += weights[topology.EdgeIds[slot]];
            }

            if (!(total > 0d))
            {
                return -1;
            }

            // The first slot whose running total exceeds the draw; the last one of positive weight if rounding hides it.
            var draw = random.NextDouble() * total;
            var chosen = -1;
            var sum = 0d;
            for (var slot = from; slot < to && !(sum > draw); slot++)
            {
                var w = weights[topology.EdgeIds[slot]];
                sum += w;
                chosen = w > 0d ? slot : chosen;
            }

            weights[topology.EdgeIds[chosen]] *= factor;
            return chosen;
        });
    }

    private static RandomWalkResult<TVertex, TEdge> RoundRobin<TVertex, TEdge>(Topology<TVertex, TEdge> topology, TVertex start, int steps)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var at = topology.GetRequiredId(start, nameof(start));
        ArgumentOutOfRangeException.ThrowIfNegative(steps);

        var visits = new int[topology.VertexCount];
        return Walk(topology, at, steps, vertex =>
        {
            var degree = topology.Degree(vertex);
            if (degree == 0)
            {
                return -1;
            }

            var turn = visits[vertex];
            visits[vertex] = turn + 1 == degree ? 0 : turn + 1;
            return topology.Offsets[vertex] + turn;
        });
    }

    /// <summary>Follows the adjacency slot that <paramref name="choose"/> returns for each vertex, until it returns -1.</summary>
    private static RandomWalkResult<TVertex, TEdge> Walk<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int at, int steps, Func<int, int> choose)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = new List<TVertex> { topology.Vertices[at] };
        var edges = new List<TEdge>();
        while (edges.Count < steps && choose(at) is >= 0 and var slot)
        {
            at = topology.Neighbors[slot];
            edges.Add(topology.Edges[topology.EdgeIds[slot]]);
            vertices.Add(topology.Vertices[at]);
        }

        return new RandomWalkResult<TVertex, TEdge>([.. vertices], [.. edges]);
    }
}
