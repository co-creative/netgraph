using Net.Code.Graph.Algorithms.Measurements;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Degree and distance measurements for directed and undirected graphs.
/// </summary>
public static class GraphMeasurementExtensions
{
    /// <summary>
    /// Computes out-degree for a directed graph vertex.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Out-degree, or 0 when the vertex is not in the graph.</returns>
    public static int OutDegree<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex vertex)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertex);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        return topology.TryGetId(vertex, out var id) ? topology.Degree(id) : 0;
    }

    /// <summary>
    /// Computes in-degree for a directed graph vertex.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertex">The vertex.</param>
    /// <returns>In-degree, or 0 when the vertex is not in the graph.</returns>
    public static int InDegree<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex vertex)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertex);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        if (!topology.TryGetId(vertex, out var id))
        {
            return 0;
        }

        var reverse = topology.Reverse;
        return reverse.Offsets[id + 1] - reverse.Offsets[id];
    }

    /// <summary>
    /// Computes out-degrees for all known vertices in a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Out-degree map, in vertex insertion order.</returns>
    public static IReadOnlyDictionary<TVertex, int> OutDegrees<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        return ToDictionary(topology, MeasurementCore.Degrees(topology));
    }

    /// <summary>
    /// Computes in-degrees for all known vertices in a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>In-degree map, in vertex insertion order.</returns>
    public static IReadOnlyDictionary<TVertex, int> InDegrees<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var degrees = new int[topology.VertexCount];
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            degrees[topology.Targets[e]]++;
        }

        return ToDictionary(topology, degrees);
    }

    /// <summary>
    /// Computes eccentricity for a directed graph vertex using Dijkstra distances.
    /// </summary>
    /// <remarks>
    /// <paramref name="weight"/> is called once for every edge; a weight is checked when the search reaches its edge, so
    /// an invalid weight that <paramref name="source"/> cannot reach does not throw.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The source vertex.</param>
    /// <param name="weight">Edge weight selector (non-negative, finite).</param>
    /// <returns>The largest distance from <paramref name="source"/> to any vertex, or <see cref="double.PositiveInfinity"/> when some vertex is unreachable from it.</returns>
    /// <exception cref="ArgumentException"><paramref name="source"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An examined edge has a negative or non-finite weight.</exception>
    public static double Eccentricity<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Eccentricity(Topology<TVertex, TEdge>.Of(graph), source, weight);
    }

    /// <summary>
    /// Computes radius for a directed graph using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Edge weight selector (non-negative, finite).</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>The smallest eccentricity, or <see cref="double.PositiveInfinity"/> when no vertex reaches every other vertex.</returns>
    public static double Radius<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.DistanceMetrics(weight, cancellationToken).Radius;

    /// <summary>
    /// Computes diameter for a directed graph using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Edge weight selector (non-negative, finite).</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>The largest eccentricity, or <see cref="double.PositiveInfinity"/> when the graph is not (strongly) connected.</returns>
    public static double Diameter<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.DistanceMetrics(weight, cancellationToken).Diameter;

    /// <summary>
    /// Computes eccentricities, radius, diameter, and centers for a directed graph using Dijkstra distances.
    /// A vertex that cannot reach every other vertex has an infinite eccentricity, so a graph that is not
    /// (strongly) connected has an infinite diameter, and an infinite radius when no vertex reaches all others.
    /// </summary>
    /// <remarks>
    /// <paramref name="weight"/> is called once for every edge, before the searches start. On a machine with more than
    /// one processor, graphs from a measured size run the searches in parallel; the result is the same either way.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Edge weight selector (non-negative, finite).</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>Distance metrics result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An examined edge has a negative or non-finite weight.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static DistanceMetricsResult<TVertex> DistanceMetrics<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return DistanceMetrics(Topology<TVertex, TEdge>.Of(graph), weight, cancellationToken);
    }

    /// <summary>
    /// Computes degree for an undirected graph vertex.
    /// Self-loops contribute two to the degree.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Degree value, or 0 when the vertex is not in the graph.</returns>
    public static int Degree<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex vertex)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertex);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        return topology.TryGetId(vertex, out var id) ? MeasurementCore.Degree(topology, id) : 0;
    }

    /// <summary>
    /// Computes degrees for all known vertices in an undirected graph.
    /// Self-loops contribute two to a vertex degree.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Degree map, in vertex insertion order.</returns>
    public static IReadOnlyDictionary<TVertex, int> Degrees<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        return ToDictionary(topology, MeasurementCore.Degrees(topology));
    }

    /// <summary>
    /// Computes eccentricity for an undirected graph vertex using Dijkstra distances.
    /// </summary>
    /// <remarks>
    /// <paramref name="weight"/> is called once for every edge; a weight is checked when the search reaches its edge, so
    /// an invalid weight that <paramref name="source"/> cannot reach does not throw.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The source vertex.</param>
    /// <param name="weight">Edge weight selector (non-negative, finite).</param>
    /// <returns>The largest distance from <paramref name="source"/> to any vertex, or <see cref="double.PositiveInfinity"/> when some vertex is unreachable from it.</returns>
    /// <exception cref="ArgumentException"><paramref name="source"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An examined edge has a negative or non-finite weight.</exception>
    public static double Eccentricity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Eccentricity(Topology<TVertex, TEdge>.Of(graph), source, weight);
    }

    /// <summary>
    /// Computes radius for an undirected graph using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Edge weight selector (non-negative, finite).</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>The smallest eccentricity, or <see cref="double.PositiveInfinity"/> when no vertex reaches every other vertex.</returns>
    public static double Radius<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.DistanceMetrics(weight, cancellationToken).Radius;

    /// <summary>
    /// Computes diameter for an undirected graph using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Edge weight selector (non-negative, finite).</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>The largest eccentricity, or <see cref="double.PositiveInfinity"/> when the graph is not (strongly) connected.</returns>
    public static double Diameter<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.DistanceMetrics(weight, cancellationToken).Diameter;

    /// <summary>
    /// Computes eccentricities, radius, diameter, and centers for an undirected graph using Dijkstra distances.
    /// A vertex that cannot reach every other vertex has an infinite eccentricity, so a graph that is not
    /// (strongly) connected has an infinite diameter, and an infinite radius when no vertex reaches all others.
    /// </summary>
    /// <remarks>
    /// <paramref name="weight"/> is called once for every edge, before the searches start. On a machine with more than
    /// one processor, graphs from a measured size run the searches in parallel; the result is the same either way.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Edge weight selector (non-negative, finite).</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>Distance metrics result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An examined edge has a negative or non-finite weight.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static DistanceMetricsResult<TVertex> DistanceMetrics<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return DistanceMetrics(Topology<TVertex, TEdge>.Of(graph), weight, cancellationToken);
    }

    /// <summary>Distance metrics with the parallel path chosen by size; tests pass <paramref name="parallel"/> directly.</summary>
    internal static DistanceMetricsResult<TVertex> DistanceMetrics<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        Func<TEdge, double> weight,
        CancellationToken cancellationToken,
        bool? parallel = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(weight);

        var n = topology.VertexCount;
        var weights = MeasurementCore.EvaluateWeights(topology, weight);
        var eccentricities = MeasurementCore.Eccentricities(
            topology,
            weights,
            parallel ?? (n >= MeasurementCore.ParallelThreshold && Environment.ProcessorCount > 1),
            cancellationToken);

        var byVertex = new Dictionary<TVertex, double>(n, topology.Comparer);
        for (var v = 0; v < n; v++)
        {
            byVertex.Add(topology.Vertices[v], eccentricities[v]);
        }

        if (n == 0)
        {
            return new DistanceMetricsResult<TVertex>(byVertex, 0d, 0d, []);
        }

        var radius = eccentricities.Min();
        var diameter = eccentricities.Max();
        var centers = new List<TVertex>();
        for (var v = 0; v < n; v++)
        {
            if (AreNearlyEqual(eccentricities[v], radius))
            {
                centers.Add(topology.Vertices[v]);
            }
        }

        return new DistanceMetricsResult<TVertex>(byVertex, radius, diameter, centers);
    }

    private static double Eccentricity<TVertex, TEdge>(Topology<TVertex, TEdge> topology, TVertex source, Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(weight);

        var s = topology.GetRequiredId(source, nameof(source), "source vertex");
        return MeasurementCore.Eccentricity(topology, MeasurementCore.EvaluateWeights(topology, weight), s);
    }

    private static IReadOnlyDictionary<TVertex, int> ToDictionary<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int[] degrees)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var byVertex = new Dictionary<TVertex, int>(topology.VertexCount, topology.Comparer);
        for (var v = 0; v < topology.VertexCount; v++)
        {
            byVertex.Add(topology.Vertices[v], degrees[v]);
        }

        return byVertex.AsReadOnly();
    }

    /// <summary>Equal within a relative 1e-12, so centers survive rounding in the distance sums.</summary>
    private static bool AreNearlyEqual(double left, double right)
    {
        if (double.IsInfinity(left) || double.IsInfinity(right))
        {
            return left == right;
        }

        var scale = Math.Max(1d, Math.Max(Math.Abs(left), Math.Abs(right)));
        return Math.Abs(left - right) <= 1e-12d * scale;
    }
}
