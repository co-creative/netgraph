using Net.Code.Graph.Algorithms.RandomWalks;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Random walks: from a start vertex, repeatedly follow an edge chosen at random.
/// </summary>
/// <remarks>
/// Each step chooses among the edges that leave the current vertex: on a directed graph its outgoing edges, on an
/// undirected graph every edge that touches it, a self-loop once. Without weights every such edge is equally likely,
/// so two parallel edges make their target twice as likely; with weights an edge is chosen with probability
/// proportional to its weight. The walk stops early at a vertex with nothing to choose. With a seed, the walk is the
/// same on every run and every machine. Takes O(V + E) to prepare and O(log d) per step, where <c>d</c> is the degree
/// of the current vertex, or O(1) per step without weights.
/// </remarks>
public static class RandomWalkExtensions
{
    /// <summary>
    /// Walks a directed graph at random along its edges, each outgoing edge equally likely.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative.</exception>
    public static RandomWalkResult<TVertex, TEdge> RandomWalk<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex start, int steps, int? seed = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Walk(Topology<TVertex, TEdge>.Of(graph), start, steps, weight: null, seed);
    }

    /// <summary>
    /// Walks a directed graph at random along its edges, each outgoing edge with a probability proportional to its weight.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative); called once per edge. An edge of weight 0 is never taken.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative, or a weight is negative or not finite.</exception>
    public static RandomWalkResult<TVertex, TEdge> RandomWalk<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex start, int steps, Func<TEdge, double> weight, int? seed = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);
        return Walk(Topology<TVertex, TEdge>.Of(graph), start, steps, weight, seed);
    }

    /// <summary>
    /// Walks an undirected graph at random along its edges, each edge that touches the current vertex equally likely.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative.</exception>
    public static RandomWalkResult<TVertex, TEdge> RandomWalk<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex start, int steps, int? seed = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Walk(Topology<TVertex, TEdge>.Of(graph), start, steps, weight: null, seed);
    }

    /// <summary>
    /// Walks an undirected graph at random along its edges, each edge that touches the current vertex with a
    /// probability proportional to its weight.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="start">The vertex to start from.</param>
    /// <param name="steps">The largest number of edges to follow.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative); called once per edge. An edge of weight 0 is never taken.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different walk on every call.</param>
    /// <returns>The visited vertices and the edges taken.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative, or a weight is negative or not finite.</exception>
    public static RandomWalkResult<TVertex, TEdge> RandomWalk<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, TVertex start, int steps, Func<TEdge, double> weight, int? seed = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);
        return Walk(Topology<TVertex, TEdge>.Of(graph), start, steps, weight, seed);
    }

    private static RandomWalkResult<TVertex, TEdge> Walk<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, TVertex start, int steps, Func<TEdge, double>? weight, int? seed)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var at = topology.GetRequiredId(start, nameof(start));
        ArgumentOutOfRangeException.ThrowIfNegative(steps);

        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var edgeIds = topology.EdgeIds;
        var cumulative = weight is null ? null : RandomWalkCore.CumulativeWeights(topology, weight);
        var random = seed is { } value ? new Random(value) : new Random();
        var vertices = new List<TVertex> { topology.Vertices[at] };
        var edges = new List<TEdge>();
        for (var step = 0; step < steps; step++)
        {
            int from = offsets[at], to = offsets[at + 1];
            int slot;
            if (cumulative is null)
            {
                if (from == to)
                {
                    break;
                }

                slot = from + random.Next(to - from);
            }
            else
            {
                var total = from == to ? 0d : cumulative[to - 1];
                if (!(total > 0d))
                {
                    break;
                }

                slot = RandomWalkCore.Choose(cumulative, from, to, random.NextDouble() * total);
            }

            at = neighbors[slot];
            edges.Add(topology.Edges[edgeIds[slot]]);
            vertices.Add(topology.Vertices[at]);
        }

        return new RandomWalkResult<TVertex, TEdge>([.. vertices], [.. edges]);
    }
}
