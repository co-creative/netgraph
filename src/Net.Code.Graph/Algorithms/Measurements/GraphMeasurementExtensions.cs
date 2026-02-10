using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.Algorithms.Measurements;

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
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Out-degree.</returns>
    public static int OutDegree<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex vertex,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertex);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var degree = 0;
        foreach (var edge in graph.Edges)
        {
            if (comparer.Equals(edge.Source, vertex))
            {
                degree++;
            }
        }

        return degree;
    }

    /// <summary>
    /// Computes in-degree for a directed graph vertex.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertex">The vertex.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>In-degree.</returns>
    public static int InDegree<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex vertex,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertex);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var degree = 0;
        foreach (var edge in graph.Edges)
        {
            if (comparer.Equals(edge.Target, vertex))
            {
                degree++;
            }
        }

        return degree;
    }

    /// <summary>
    /// Computes out-degrees for all known vertices in a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Out-degree map.</returns>
    public static IReadOnlyDictionary<TVertex, int> OutDegrees<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        var degrees = vertices.ToDictionary(vertex => vertex, _ => 0, comparer);

        foreach (var edge in graph.Edges)
        {
            if (!degrees.TryGetValue(edge.Source, out var degree))
            {
                degrees[edge.Source] = 1;
            }
            else
            {
                degrees[edge.Source] = degree + 1;
            }

            if (!degrees.ContainsKey(edge.Target))
            {
                degrees[edge.Target] = 0;
            }
        }

        return degrees;
    }

    /// <summary>
    /// Computes in-degrees for all known vertices in a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>In-degree map.</returns>
    public static IReadOnlyDictionary<TVertex, int> InDegrees<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        var degrees = vertices.ToDictionary(vertex => vertex, _ => 0, comparer);

        foreach (var edge in graph.Edges)
        {
            if (!degrees.TryGetValue(edge.Target, out var degree))
            {
                degrees[edge.Target] = 1;
            }
            else
            {
                degrees[edge.Target] = degree + 1;
            }

            if (!degrees.ContainsKey(edge.Source))
            {
                degrees[edge.Source] = 0;
            }
        }

        return degrees;
    }

    /// <summary>
    /// Computes eccentricity for a directed graph vertex using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The source vertex.</param>
    /// <param name="weightSelector">Edge weight selector (non-negative, finite).</param>
    /// <param name="options">Shortest-path options.</param>
    /// <returns>Eccentricity value.</returns>
    public static double Eccentricity<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(weightSelector);

        if (!graph.ContainsVertex(source))
        {
            throw new ArgumentException("The source vertex must exist in the graph.", nameof(source));
        }

        var comparer = options?.VertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        var shortestPaths = graph.Dijkstra(source, weightSelector, options);
        return GetFiniteMaximumDistance(vertices, shortestPaths.GetDistance);
    }

    /// <summary>
    /// Computes radius for a directed graph using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Edge weight selector (non-negative, finite).</param>
    /// <param name="options">Shortest-path options.</param>
    /// <returns>Radius value.</returns>
    public static double Radius<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.DistanceMetrics(weightSelector, options).Radius;

    /// <summary>
    /// Computes diameter for a directed graph using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Edge weight selector (non-negative, finite).</param>
    /// <param name="options">Shortest-path options.</param>
    /// <returns>Diameter value.</returns>
    public static double Diameter<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.DistanceMetrics(weightSelector, options).Diameter;

    /// <summary>
    /// Computes eccentricities, radius, diameter, and centers for a directed graph using Dijkstra distances.
    /// Unreachable vertices are ignored when evaluating a source vertex eccentricity.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Edge weight selector (non-negative, finite).</param>
    /// <param name="options">Shortest-path options.</param>
    /// <returns>Distance metrics result.</returns>
    public static DistanceMetricsResult<TVertex> DistanceMetrics<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weightSelector);

        var comparer = options?.VertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        var eccentricities = new Dictionary<TVertex, double>(vertices.Count, comparer);

        foreach (var source in vertices)
        {
            if (!graph.ContainsVertex(source))
            {
                eccentricities[source] = 0d;
                continue;
            }

            var shortestPaths = graph.Dijkstra(source, weightSelector, options);
            eccentricities[source] = GetFiniteMaximumDistance(vertices, shortestPaths.GetDistance);
        }

        return CreateDistanceMetricsResult(eccentricities, vertices);
    }

    /// <summary>
    /// Computes degree for an undirected graph vertex.
    /// Self-loops contribute two to the degree.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertex">The vertex.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Degree value.</returns>
    public static int Degree<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex vertex,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertex);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var degree = 0;

        foreach (var edge in graph.Edges)
        {
            var sourceMatches = comparer.Equals(edge.Source, vertex);
            var targetMatches = comparer.Equals(edge.Target, vertex);
            if (sourceMatches && targetMatches)
            {
                degree += 2;
            }
            else if (sourceMatches || targetMatches)
            {
                degree++;
            }
        }

        return degree;
    }

    /// <summary>
    /// Computes degrees for all known vertices in an undirected graph.
    /// Self-loops contribute two to a vertex degree.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Degree map.</returns>
    public static IReadOnlyDictionary<TVertex, int> Degrees<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        var degrees = vertices.ToDictionary(vertex => vertex, _ => 0, comparer);

        foreach (var edge in graph.Edges)
        {
            var source = edge.Source;
            var target = edge.Target;

            if (!degrees.ContainsKey(source))
            {
                degrees[source] = 0;
            }

            if (!degrees.ContainsKey(target))
            {
                degrees[target] = 0;
            }

            if (comparer.Equals(source, target))
            {
                degrees[source] += 2;
            }
            else
            {
                degrees[source]++;
                degrees[target]++;
            }
        }

        return degrees;
    }

    /// <summary>
    /// Computes eccentricity for an undirected graph vertex using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The source vertex.</param>
    /// <param name="weightSelector">Edge weight selector (non-negative, finite).</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Eccentricity value.</returns>
    public static double Eccentricity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(weightSelector);

        if (!graph.ContainsVertex(source))
        {
            throw new ArgumentException("The source vertex must exist in the graph.", nameof(source));
        }

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        var distances = ComputeUndirectedDistances(graph, source, weightSelector, comparer);
        return GetFiniteMaximumDistance(vertices, vertex => GetDistanceOrInfinity(vertex, distances));
    }

    /// <summary>
    /// Computes radius for an undirected graph using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Edge weight selector (non-negative, finite).</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Radius value.</returns>
    public static double Radius<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.DistanceMetrics(weightSelector, vertexComparer).Radius;

    /// <summary>
    /// Computes diameter for an undirected graph using Dijkstra distances.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Edge weight selector (non-negative, finite).</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Diameter value.</returns>
    public static double Diameter<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.DistanceMetrics(weightSelector, vertexComparer).Diameter;

    /// <summary>
    /// Computes eccentricities, radius, diameter, and centers for an undirected graph using Dijkstra distances.
    /// Unreachable vertices are ignored when evaluating a source vertex eccentricity.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Edge weight selector (non-negative, finite).</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Distance metrics result.</returns>
    public static DistanceMetricsResult<TVertex> DistanceMetrics<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weightSelector);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        var eccentricities = new Dictionary<TVertex, double>(vertices.Count, comparer);

        foreach (var source in vertices)
        {
            if (!graph.ContainsVertex(source))
            {
                eccentricities[source] = 0d;
                continue;
            }

            var distances = ComputeUndirectedDistances(graph, source, weightSelector, comparer);
            eccentricities[source] = GetFiniteMaximumDistance(vertices, vertex => GetDistanceOrInfinity(vertex, distances));
        }

        return CreateDistanceMetricsResult(eccentricities, vertices);
    }

    private static List<TVertex> GetOrderedVertices<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = new List<TVertex>();
        var seen = new HashSet<TVertex>(comparer);

        foreach (var vertex in graph.Vertices)
        {
            if (seen.Add(vertex))
            {
                vertices.Add(vertex);
            }
        }

        foreach (var edge in graph.Edges)
        {
            if (seen.Add(edge.Source))
            {
                vertices.Add(edge.Source);
            }

            if (seen.Add(edge.Target))
            {
                vertices.Add(edge.Target);
            }
        }

        return vertices;
    }

    private static List<TVertex> GetOrderedVertices<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = new List<TVertex>();
        var seen = new HashSet<TVertex>(comparer);

        foreach (var vertex in graph.Vertices)
        {
            if (seen.Add(vertex))
            {
                vertices.Add(vertex);
            }
        }

        foreach (var edge in graph.Edges)
        {
            if (seen.Add(edge.Source))
            {
                vertices.Add(edge.Source);
            }

            if (seen.Add(edge.Target))
            {
                vertices.Add(edge.Target);
            }
        }

        return vertices;
    }

    private static DistanceMetricsResult<TVertex> CreateDistanceMetricsResult<TVertex>(
        IReadOnlyDictionary<TVertex, double> eccentricities,
        IReadOnlyList<TVertex> orderedVertices)
        where TVertex : notnull
    {
        if (eccentricities.Count == 0)
        {
            return new DistanceMetricsResult<TVertex>(
                eccentricities,
                0d,
                0d,
                Array.Empty<TVertex>());
        }

        var radius = eccentricities.Values.Min();
        var diameter = eccentricities.Values.Max();
        var centers = orderedVertices
            .Where(vertex => eccentricities.TryGetValue(vertex, out var eccentricity) && AreNearlyEqual(eccentricity, radius))
            .ToArray();

        return new DistanceMetricsResult<TVertex>(
            eccentricities,
            radius,
            diameter,
            centers);
    }

    private static double GetFiniteMaximumDistance<TVertex>(
        IReadOnlyList<TVertex> vertices,
        Func<TVertex, double> distanceSelector)
        where TVertex : notnull
    {
        var maxDistance = 0d;
        foreach (var vertex in vertices)
        {
            var distance = distanceSelector(vertex);
            if (double.IsPositiveInfinity(distance))
            {
                continue;
            }

            if (distance > maxDistance)
            {
                maxDistance = distance;
            }
        }

        return maxDistance;
    }

    private static Dictionary<TVertex, double> ComputeUndirectedDistances<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var distances = new Dictionary<TVertex, double>(comparer) { [source] = 0d };
        var queue = new PriorityQueue<TVertex, (double Distance, long Sequence)>();
        var settled = new HashSet<TVertex>(comparer);
        long sequence = 0;

        queue.Enqueue(source, (0d, sequence++));

        while (queue.Count > 0)
        {
            if (!queue.TryDequeue(out var current, out var priority))
            {
                break;
            }

            var vertex = current!;
            if (!distances.TryGetValue(vertex, out var currentDistance) || priority.Distance > currentDistance)
            {
                continue;
            }

            if (!settled.Add(vertex))
            {
                continue;
            }

            foreach (var edge in graph.AdjacentEdges(vertex))
            {
                var weight = weightSelector(edge);
                EnsureNonNegativeFiniteWeight(weight, nameof(weightSelector));

                var neighbor = comparer.Equals(edge.Source, vertex)
                    ? edge.Target
                    : edge.Source;
                var tentative = currentDistance + weight;

                if (!distances.TryGetValue(neighbor, out var existing) || tentative < existing)
                {
                    distances[neighbor] = tentative;
                    queue.Enqueue(neighbor, (tentative, sequence++));
                }
            }
        }

        return distances;
    }

    private static double GetDistanceOrInfinity<TVertex>(
        TVertex vertex,
        IReadOnlyDictionary<TVertex, double> distances)
        where TVertex : notnull =>
        distances.TryGetValue(vertex, out var distance) ? distance : double.PositiveInfinity;

    private static bool AreNearlyEqual(double left, double right)
    {
        var scale = Math.Max(1d, Math.Max(Math.Abs(left), Math.Abs(right)));
        return Math.Abs(left - right) <= 1e-12d * scale;
    }

    private static void EnsureNonNegativeFiniteWeight(double weight, string parameterName)
    {
        if (double.IsNaN(weight) || double.IsInfinity(weight))
        {
            throw new ArgumentOutOfRangeException(parameterName, "Edge weights must be finite numbers.");
        }

        if (weight < 0d)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Edge weights must be non-negative.");
        }
    }
}
