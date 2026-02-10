using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Structure;

namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Shortest path algorithms for directed graphs.
/// </summary>
public static class ShortestPathExtensions
{
    /// <summary>
    /// Computes shortest paths from a source using Bellman-Ford.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The source vertex.</param>
    /// <param name="weightSelector">Gets edge weight (may be negative).</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>Bellman-Ford result.</returns>
    public static BellmanFordResult<TVertex> BellmanFord<TVertex, TEdge>(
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
        var distances = new Dictionary<TVertex, double>(comparer) { [source] = 0d };
        var predecessors = new Dictionary<TVertex, TVertex>(comparer);
        var vertices = graph.Vertices.ToArray();

        for (var i = 0; i < vertices.Length - 1; i++)
        {
            var changed = false;
            foreach (var edge in graph.Edges)
            {
                if (!distances.TryGetValue(edge.Source, out var sourceDistance))
                {
                    continue;
                }

                var weight = weightSelector(edge);
                EnsureFiniteWeight(weight, nameof(weightSelector));

                var tentative = sourceDistance + weight;
                if (!distances.TryGetValue(edge.Target, out var targetDistance) || tentative < targetDistance)
                {
                    distances[edge.Target] = tentative;
                    predecessors[edge.Target] = edge.Source;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }

        var negativeCycleVertices = new HashSet<TVertex>(comparer);
        foreach (var edge in graph.Edges)
        {
            if (!distances.TryGetValue(edge.Source, out var sourceDistance))
            {
                continue;
            }

            var weight = weightSelector(edge);
            EnsureFiniteWeight(weight, nameof(weightSelector));

            var tentative = sourceDistance + weight;
            if (!distances.TryGetValue(edge.Target, out var targetDistance) || tentative < targetDistance)
            {
                negativeCycleVertices.Add(edge.Source);
                negativeCycleVertices.Add(edge.Target);
            }
        }

        var pathResult = new ShortestPathResult<TVertex>(source, distances, predecessors, comparer);
        return new BellmanFordResult<TVertex>(pathResult, negativeCycleVertices.ToArray());
    }

    /// <summary>
    /// Computes shortest paths from a source using Dijkstra's algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The source vertex.</param>
    /// <param name="weightSelector">Gets the non-negative edge weight.</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>Shortest path result.</returns>
    public static ShortestPathResult<TVertex> Dijkstra<TVertex, TEdge>(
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
        var distances = new Dictionary<TVertex, double>(comparer) { [source] = 0d };
        var predecessors = new Dictionary<TVertex, TVertex>(comparer);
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

            foreach (var edge in graph.OutEdges(vertex))
            {
                var weight = weightSelector(edge);
                EnsureNonNegative(weight, nameof(weightSelector));

                var target = edge.Target;
                var tentative = currentDistance + weight;
                if (!distances.TryGetValue(target, out var existing) || tentative < existing)
                {
                    distances[target] = tentative;
                    predecessors[target] = current;
                    queue.Enqueue(target, (tentative, sequence++));
                }
            }
        }

        return new ShortestPathResult<TVertex>(source, distances, predecessors, comparer);
    }

    /// <summary>
    /// Computes shortest paths from a source using the A* algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The source vertex.</param>
    /// <param name="goal">Goal vertex used for heuristic termination.</param>
    /// <param name="weightSelector">Gets the non-negative edge weight.</param>
    /// <param name="heuristicSelector">Gets a heuristic estimate from a vertex to the goal.</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>Shortest path result.</returns>
    public static ShortestPathResult<TVertex> AStar<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        TVertex goal,
        Func<TEdge, double> weightSelector,
        Func<TVertex, double> heuristicSelector,
        ShortestPathOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(goal);
        ArgumentNullException.ThrowIfNull(weightSelector);
        ArgumentNullException.ThrowIfNull(heuristicSelector);

        if (!graph.ContainsVertex(source))
        {
            throw new ArgumentException("The source vertex must exist in the graph.", nameof(source));
        }

        if (!graph.ContainsVertex(goal))
        {
            throw new ArgumentException("The goal vertex must exist in the graph.", nameof(goal));
        }

        var comparer = options?.VertexComparer ?? EqualityComparer<TVertex>.Default;
        var distances = new Dictionary<TVertex, double>(comparer) { [source] = 0d };
        var predecessors = new Dictionary<TVertex, TVertex>(comparer);
        var queue = new PriorityQueue<TVertex, (double Score, long Sequence)>();
        var closed = new HashSet<TVertex>(comparer);
        long sequence = 0;

        var sourceHeuristic = heuristicSelector(source);
        EnsureFiniteHeuristic(sourceHeuristic, nameof(heuristicSelector));
        queue.Enqueue(source, (sourceHeuristic, sequence++));

        while (queue.Count > 0)
        {
            if (!queue.TryDequeue(out var current, out _))
            {
                break;
            }

            var vertex = current!;

            if (!closed.Add(vertex))
            {
                continue;
            }

            if (comparer.Equals(vertex, goal))
            {
                break;
            }

            var currentDistance = distances[vertex];
            foreach (var edge in graph.OutEdges(vertex))
            {
                var weight = weightSelector(edge);
                EnsureNonNegative(weight, nameof(weightSelector));

                var target = edge.Target;
                var tentative = currentDistance + weight;
                if (!distances.TryGetValue(target, out var existing) || tentative < existing)
                {
                    distances[target] = tentative;
                    predecessors[target] = vertex;
                    var heuristic = heuristicSelector(target);
                    EnsureFiniteHeuristic(heuristic, nameof(heuristicSelector));
                    var score = tentative + heuristic;
                    queue.Enqueue(target, (score, sequence++));
                }
            }
        }

        return new ShortestPathResult<TVertex>(source, distances, predecessors, comparer);
    }

    /// <summary>
    /// Computes shortest paths from a source in a directed acyclic graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="source">The source vertex.</param>
    /// <param name="weightSelector">Gets the edge weight (finite, may be negative).</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>Shortest path result.</returns>
    public static ShortestPathResult<TVertex> DagShortestPaths<TVertex, TEdge>(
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
        var topologicalSort = graph.TopologicalSort(comparer);
        if (topologicalSort.HasCycle)
        {
            throw new InvalidOperationException("DAG shortest paths require an acyclic directed graph.");
        }

        var distances = new Dictionary<TVertex, double>(comparer) { [source] = 0d };
        var predecessors = new Dictionary<TVertex, TVertex>(comparer);

        foreach (var vertex in topologicalSort.Order)
        {
            if (!distances.TryGetValue(vertex, out var currentDistance))
            {
                continue;
            }

            foreach (var edge in graph.OutEdges(vertex))
            {
                var weight = weightSelector(edge);
                EnsureFiniteWeight(weight, nameof(weightSelector));

                var tentative = currentDistance + weight;
                var target = edge.Target;
                if (!distances.TryGetValue(target, out var existing) || tentative < existing)
                {
                    distances[target] = tentative;
                    predecessors[target] = vertex;
                }
            }
        }

        return new ShortestPathResult<TVertex>(source, distances, predecessors, comparer);
    }

    /// <summary>
    /// Computes all-pairs shortest paths using the Floyd-Warshall algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Gets edge weight (finite, may be negative).</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>All-pairs shortest-path result.</returns>
    public static AllPairsShortestPathResult<TVertex> FloydWarshall<TVertex, TEdge>(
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
        var distances = new Dictionary<TVertex, Dictionary<TVertex, double>>(vertices.Count, comparer);
        var next = new Dictionary<TVertex, Dictionary<TVertex, TVertex>>(vertices.Count, comparer);

        foreach (var vertex in vertices)
        {
            distances[vertex] = new Dictionary<TVertex, double>(comparer)
            {
                [vertex] = 0d
            };

            next[vertex] = new Dictionary<TVertex, TVertex>(comparer)
            {
                [vertex] = vertex
            };
        }

        foreach (var edge in graph.Edges)
        {
            var weight = weightSelector(edge);
            EnsureFiniteWeight(weight, nameof(weightSelector));

            var sourceRow = distances[edge.Source];
            if (!sourceRow.TryGetValue(edge.Target, out var existing) || weight < existing)
            {
                sourceRow[edge.Target] = weight;
                next[edge.Source][edge.Target] = edge.Target;
            }
        }

        foreach (var pivot in vertices)
        {
            foreach (var source in vertices)
            {
                var sourceRow = distances[source];
                if (!sourceRow.TryGetValue(pivot, out var sourceToPivot))
                {
                    continue;
                }

                foreach (var target in vertices)
                {
                    var pivotRow = distances[pivot];
                    if (!pivotRow.TryGetValue(target, out var pivotToTarget))
                    {
                        continue;
                    }

                    var candidate = sourceToPivot + pivotToTarget;
                    if (double.IsNaN(candidate) || double.IsInfinity(candidate))
                    {
                        continue;
                    }

                    if (!sourceRow.TryGetValue(target, out var current) || candidate < current)
                    {
                        sourceRow[target] = candidate;
                        if (next[source].TryGetValue(pivot, out var nextHop))
                        {
                            next[source][target] = nextHop;
                        }
                    }
                }
            }
        }

        var hasNegativeCycle = vertices.Any(vertex =>
            distances.TryGetValue(vertex, out var row) &&
            row.TryGetValue(vertex, out var diagonal) &&
            diagonal < 0d);

        return CreateAllPairsResult(vertices, distances, next, comparer, hasNegativeCycle);
    }

    /// <summary>
    /// Computes all-pairs shortest paths using Johnson's algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Gets edge weight (finite, may be negative).</param>
    /// <param name="options">Algorithm options.</param>
    /// <returns>All-pairs shortest-path result.</returns>
    /// <exception cref="InvalidOperationException">The graph has a negative cycle.</exception>
    public static AllPairsShortestPathResult<TVertex> Johnson<TVertex, TEdge>(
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
        var weightedEdges = graph.Edges
            .Select(edge =>
            {
                var weight = weightSelector(edge);
                EnsureFiniteWeight(weight, nameof(weightSelector));
                return new WeightedEdge<TVertex>(edge.Source, edge.Target, weight);
            })
            .ToArray();

        var potentials = vertices.ToDictionary(vertex => vertex, _ => 0d, comparer);
        for (var i = 0; i < vertices.Count - 1; i++)
        {
            var changed = false;
            foreach (var edge in weightedEdges)
            {
                var sourcePotential = potentials[edge.Source];
                var candidate = sourcePotential + edge.Weight;
                if (candidate < potentials[edge.Target])
                {
                    potentials[edge.Target] = candidate;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }

        foreach (var edge in weightedEdges)
        {
            if (potentials[edge.Source] + edge.Weight < potentials[edge.Target])
            {
                throw new InvalidOperationException(
                    "Johnson shortest paths require a graph without negative cycles.");
            }
        }

        var distances = new Dictionary<TVertex, Dictionary<TVertex, double>>(vertices.Count, comparer);
        var next = new Dictionary<TVertex, Dictionary<TVertex, TVertex>>(vertices.Count, comparer);
        foreach (var vertex in vertices)
        {
            distances[vertex] = new Dictionary<TVertex, double>(comparer)
            {
                [vertex] = 0d
            };

            next[vertex] = new Dictionary<TVertex, TVertex>(comparer)
            {
                [vertex] = vertex
            };
        }

        foreach (var source in vertices)
        {
            var shortestPaths = graph.Dijkstra(
                source,
                edge =>
                {
                    var weight = weightSelector(edge);
                    EnsureFiniteWeight(weight, nameof(weightSelector));
                    var reweighted = weight + potentials[edge.Source] - potentials[edge.Target];
                    if (reweighted < 0d && reweighted > -1e-12d)
                    {
                        reweighted = 0d;
                    }

                    if (reweighted < 0d)
                    {
                        throw new InvalidOperationException(
                            "Johnson reweighting produced a negative edge, indicating inconsistent input weights.");
                    }

                    return reweighted;
                },
                options);

            var sourceDistances = distances[source];
            foreach (var target in vertices)
            {
                if (!shortestPaths.Distances.TryGetValue(target, out var reweightedDistance))
                {
                    continue;
                }

                var originalDistance = reweightedDistance - potentials[source] + potentials[target];
                sourceDistances[target] = originalDistance;

                if (comparer.Equals(source, target))
                {
                    next[source][target] = target;
                    continue;
                }

                if (shortestPaths.TryGetPath(target, out var path) && path.Count > 1)
                {
                    next[source][target] = path[1];
                }
            }
        }

        return CreateAllPairsResult(vertices, distances, next, comparer, hasNegativeCycle: false);
    }

    private static AllPairsShortestPathResult<TVertex> CreateAllPairsResult<TVertex>(
        IReadOnlyList<TVertex> vertices,
        IReadOnlyDictionary<TVertex, Dictionary<TVertex, double>> distances,
        IReadOnlyDictionary<TVertex, Dictionary<TVertex, TVertex>> next,
        IEqualityComparer<TVertex> comparer,
        bool hasNegativeCycle)
        where TVertex : notnull
    {
        var readOnlyDistances = new Dictionary<TVertex, IReadOnlyDictionary<TVertex, double>>(vertices.Count, comparer);
        var readOnlyNext = new Dictionary<TVertex, IReadOnlyDictionary<TVertex, TVertex>>(vertices.Count, comparer);

        foreach (var vertex in vertices)
        {
            if (!distances.TryGetValue(vertex, out var distanceRow))
            {
                distanceRow = new Dictionary<TVertex, double>(comparer);
            }

            if (!next.TryGetValue(vertex, out var nextRow))
            {
                nextRow = new Dictionary<TVertex, TVertex>(comparer);
            }

            readOnlyDistances[vertex] = new Dictionary<TVertex, double>(distanceRow, comparer);
            readOnlyNext[vertex] = new Dictionary<TVertex, TVertex>(nextRow, comparer);
        }

        return new AllPairsShortestPathResult<TVertex>(
            vertices.ToArray(),
            readOnlyDistances,
            readOnlyNext,
            comparer,
            hasNegativeCycle);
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

    private readonly record struct WeightedEdge<TVertex>(TVertex Source, TVertex Target, double Weight);

    private static void EnsureNonNegative(double weight, string parameterName)
    {
        EnsureFiniteWeight(weight, parameterName);
        if (weight < 0d)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Edge weights must be non-negative.");
        }
    }

    private static void EnsureFiniteWeight(double weight, string parameterName)
    {
        if (double.IsNaN(weight) || double.IsInfinity(weight))
        {
            throw new ArgumentOutOfRangeException(parameterName, "Edge weights must be finite numbers.");
        }
    }

    private static void EnsureFiniteHeuristic(double heuristic, string parameterName)
    {
        if (double.IsNaN(heuristic) || double.IsInfinity(heuristic))
        {
            throw new ArgumentOutOfRangeException(parameterName, "Heuristic values must be finite numbers.");
        }
    }
}
