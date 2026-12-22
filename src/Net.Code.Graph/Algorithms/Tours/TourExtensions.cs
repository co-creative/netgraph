using Net.Code.Graph.Algorithms.Exact;
using Net.Code.Graph.Algorithms.Tours;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// The traveling salesman problem: a short closed tour through every vertex by a heuristic, or the shortest one.
/// </summary>
public static class TourExtensions
{
    /// <summary>
    /// Finds a short closed tour that visits every vertex of a connected undirected graph and returns to the start,
    /// with the nearest-neighbor heuristic improved by 2-opt moves.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The result is a heuristic answer, not necessarily the shortest tour: finding that is NP-hard. The method works
    /// on shortest-path distances, so the graph does not have to be complete: where two consecutive vertices of the
    /// tour are not adjacent, the tour follows a shortest path between them. It starts from the nearest unvisited
    /// vertex at every step (ties to the vertex added first), then applies 2-opt moves, which replace two edges of the
    /// tour by two shorter ones, until none helps. The result is the same on every run. On points in the plane the
    /// tour is usually within a few percent of the shortest; there is no guaranteed bound.
    /// </para>
    /// <para>
    /// Takes O(V · (V + E) log V) for the distances, O(V²) memory for them, and O(V²) per round of 2-opt moves.
    /// </para>
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph; must be connected.</param>
    /// <param name="weight">Gets the length of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The tour, from the first vertex of the graph; an empty tour for a graph without vertices.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A weight is negative or not finite.</exception>
    /// <exception cref="InvalidOperationException">The graph is not connected.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static TourResult<TVertex, TEdge> ApproximateTravelingSalesmanTour<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);
        var topology = Topology<TVertex, TEdge>.Of(graph);
        return Compute(topology, start: 0, weight, cancellationToken);
    }

    /// <summary>
    /// Finds a short closed tour that visits every vertex of a connected undirected graph, from a given start vertex
    /// and back, with the nearest-neighbor heuristic improved by 2-opt moves.
    /// </summary>
    /// <remarks>
    /// The result is a heuristic answer, not necessarily the shortest tour; see
    /// <see cref="ApproximateTravelingSalesmanTour{TVertex, TEdge}(IReadOnlyUndirectedGraph{TVertex, TEdge}, Func{TEdge, double}, CancellationToken)"/>
    /// for how it is found and what it costs.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph; must be connected.</param>
    /// <param name="start">The vertex the tour starts and ends at.</param>
    /// <param name="weight">Gets the length of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The tour from <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A weight is negative or not finite.</exception>
    /// <exception cref="InvalidOperationException">The graph is not connected.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static TourResult<TVertex, TEdge> ApproximateTravelingSalesmanTour<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex start,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var startId = topology.GetRequiredId(start, nameof(start));
        ArgumentNullException.ThrowIfNull(weight);
        return Compute(topology, startId, weight, cancellationToken);
    }

    /// <summary>
    /// Finds the shortest closed tour that visits every vertex of a connected undirected graph and returns to the first
    /// vertex, or the best tour it can find within the limits.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The tour is measured as for
    /// <see cref="ApproximateTravelingSalesmanTour{TVertex, TEdge}(IReadOnlyUndirectedGraph{TVertex, TEdge}, Func{TEdge, double}, CancellationToken)"/>:
    /// the graph does not have to be complete, and where two consecutive vertices of the tour are not adjacent, it
    /// follows a shortest path between them. The search starts from that heuristic tour, so its answer is never longer.
    /// </para>
    /// <para>
    /// Finding the shortest tour is NP-hard: the search, a branch and bound with Held–Karp bounds, takes exponential
    /// time in the worst case. Set limits in <paramref name="options"/> for more than a few dozen vertices. When a limit
    /// stops the search, <see cref="ExactTourResult{TVertex, TEdge}.LowerBound"/> tells how much shorter a tour could
    /// still be. The heuristic tour and the distances between all pairs of vertices, O(V · (V + E) log V) time and O(V²)
    /// memory, are computed whatever the limits are.
    /// </para>
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph; must be connected.</param>
    /// <param name="weight">Gets the length of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="options">The limits of the search; without them it runs until the tour is proved shortest.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The best tour, from the first vertex of the graph, and a lower bound on the length of any tour.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A weight is negative or not finite.</exception>
    /// <exception cref="InvalidOperationException">The graph is not connected.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static ExactTourResult<TVertex, TEdge> OptimalTravelingSalesmanTour<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        ExactSearchOptions? options = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var budget = new SearchBudget(options, cancellationToken);
        var weights = Weights(topology, weight);
        if (topology.VertexCount == 0)
        {
            return new ExactTourResult<TVertex, TEdge>(Empty<TVertex, TEdge>(), 0d, isOptimal: true);
        }

        var (distance, via) = Distances(topology, weights, start: 0, cancellationToken);
        var heuristic = TourCore.Tour(distance, start: 0, cancellationToken);
        var (order, lowerBound, finished) = ExactTourCore.Shortest(distance, heuristic, budget);
        var tour = Walk(topology, weights, order, via);
        return new ExactTourResult<TVertex, TEdge>(tour, finished ? tour.Cost : Math.Min(lowerBound, tour.Cost), finished);
    }

    private static TourResult<TVertex, TEdge> Compute<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, int start, Func<TEdge, double> weight, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var weights = Weights(topology, weight);
        if (topology.VertexCount == 0)
        {
            return Empty<TVertex, TEdge>();
        }

        var (distance, via) = Distances(topology, weights, start, cancellationToken);
        return Walk(topology, weights, TourCore.Tour(distance, start, cancellationToken), via);
    }

    private static TourResult<TVertex, TEdge> Empty<TVertex, TEdge>() => new([], [], [], 0d);

    private static double[] Weights<TVertex, TEdge>(Topology<TVertex, TEdge> topology, Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var weights = new double[topology.EdgeCount];
        for (var e = 0; e < weights.Length; e++)
        {
            var w = weight(topology.Edges[e]);
            if (!double.IsFinite(w) || w < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(weight), w, "Every weight must be finite and non-negative.");
            }

            weights[e] = w;
        }

        return weights;
    }

    /// <summary>The shortest-path distances between all pairs of a graph that must be connected.</summary>
    private static (double[,] Distance, int[,] Via) Distances<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, double[] weights, int start, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var (distance, via) = TourCore.AllPairs(topology, weights, cancellationToken);
        for (var v = 0; v < topology.VertexCount; v++)
        {
            if (double.IsPositiveInfinity(distance[start, v]))
            {
                throw new InvalidOperationException("A tour through every vertex needs a connected graph.");
            }
        }

        return (distance, via);
    }

    /// <summary>The closed walk that visits the vertices in the order of <paramref name="tour"/> along shortest paths.</summary>
    private static TourResult<TVertex, TEdge> Walk<TVertex, TEdge>(Topology<TVertex, TEdge> topology, double[] weights, int[] tour, int[,] via)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = tour.Length;
        var order = StructureCore.ToVertices(topology, tour, n);
        var vertices = new List<TVertex> { order[0] };
        var edges = new List<TEdge>();
        var cost = 0d;
        var leg = new List<int>();
        for (var i = 0; i < n && n > 1; i++)
        {
            // The shortest path from tour[i] to the next stop, walked back from the stop by the edges it was reached by.
            var from = tour[i];
            var to = tour[(i + 1) % n];
            leg.Clear();
            for (var at = to; at != from;)
            {
                var edge = via[from, at];
                leg.Add(edge);
                at = topology.Opposite(edge, at);
            }

            var position = from;
            for (var k = leg.Count - 1; k >= 0; k--)
            {
                position = topology.Opposite(leg[k], position);
                edges.Add(topology.Edges[leg[k]]);
                vertices.Add(topology.Vertices[position]);
                cost += weights[leg[k]];
            }
        }

        return new TourResult<TVertex, TEdge>(order, [.. vertices], [.. edges], cost);
    }
}
