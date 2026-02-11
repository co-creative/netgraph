using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.Ranking;

/// <summary>
/// Ranking and centrality algorithms.
/// </summary>
public static class RankingExtensions
{
    /// <summary>
    /// Computes PageRank scores for a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">PageRank options.</param>
    /// <returns>PageRank result.</returns>
    public static PageRankResult<TVertex> PageRank<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        PageRankOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = options?.VertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        return ComputePageRank(
            vertices,
            vertex => graph.OutEdges(vertex).Select(edge => edge.Target),
            options,
            comparer);
    }

    /// <summary>
    /// Computes PageRank scores for an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">PageRank options.</param>
    /// <returns>PageRank result.</returns>
    public static PageRankResult<TVertex> PageRank<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        PageRankOptions<TVertex>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = options?.VertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        return ComputePageRank(
            vertices,
            vertex => graph.AdjacentEdges(vertex)
                .Select(edge => comparer.Equals(edge.Source, vertex) ? edge.Target : edge.Source),
            options,
            comparer);
    }

    /// <summary>
    /// Computes closeness and betweenness centrality for a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Centrality metrics result.</returns>
    public static CentralityMetricsResult<TVertex> CentralityMetrics<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        return ComputeCentrality(
            vertices,
            vertex => graph.OutEdges(vertex).Select(edge => edge.Target),
            comparer,
            directed: true);
    }

    /// <summary>
    /// Computes closeness and betweenness centrality for an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Centrality metrics result.</returns>
    public static CentralityMetricsResult<TVertex> CentralityMetrics<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        return ComputeCentrality(
            vertices,
            vertex => graph.AdjacentEdges(vertex)
                .Select(edge => comparer.Equals(edge.Source, vertex) ? edge.Target : edge.Source),
            comparer,
            directed: false);
    }

    private static PageRankResult<TVertex> ComputePageRank<TVertex>(
        IReadOnlyList<TVertex> vertices,
        Func<TVertex, IEnumerable<TVertex>> outNeighborSelector,
        PageRankOptions<TVertex>? options,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
    {
        if (vertices.Count == 0)
        {
            return new PageRankResult<TVertex>(
                new Dictionary<TVertex, double>(comparer),
                iterationCount: 0,
                converged: true);
        }

        var damping = options?.DampingFactor ?? 0.85d;
        if (damping < 0d || damping > 1d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "PageRank damping factor must be between 0 and 1.");
        }

        var maxIterations = options?.MaxIterations ?? 1000;
        if (maxIterations <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "PageRank max iterations must be positive.");
        }

        var tolerance = options?.Tolerance ?? 1e-8d;
        if (tolerance <= 0d || double.IsNaN(tolerance) || double.IsInfinity(tolerance))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "PageRank tolerance must be a positive finite number.");
        }

        var vertexCount = vertices.Count;
        var indexByVertex = vertices
            .Select((vertex, index) => (vertex, index))
            .ToDictionary(entry => entry.vertex, entry => entry.index, comparer);
        var outgoing = new List<int>[vertexCount];
        for (var i = 0; i < vertexCount; i++)
        {
            outgoing[i] = [];
        }

        for (var i = 0; i < vertexCount; i++)
        {
            foreach (var neighbor in outNeighborSelector(vertices[i]))
            {
                if (indexByVertex.TryGetValue(neighbor, out var neighborIndex))
                {
                    outgoing[i].Add(neighborIndex);
                }
            }
        }

        var rank = Enumerable.Repeat(1d / vertexCount, vertexCount).ToArray();
        var next = new double[vertexCount];
        var converged = false;
        var iterationCount = 0;

        for (var iteration = 1; iteration <= maxIterations; iteration++)
        {
            Array.Fill(next, (1d - damping) / vertexCount);
            var sinkSum = 0d;

            for (var source = 0; source < vertexCount; source++)
            {
                var sourceRank = rank[source];
                var outDegree = outgoing[source].Count;
                if (outDegree == 0)
                {
                    sinkSum += sourceRank;
                    continue;
                }

                var contribution = (damping * sourceRank) / outDegree;
                foreach (var target in outgoing[source])
                {
                    next[target] += contribution;
                }
            }

            var sinkContribution = (damping * sinkSum) / vertexCount;
            if (sinkContribution != 0d)
            {
                for (var i = 0; i < vertexCount; i++)
                {
                    next[i] += sinkContribution;
                }
            }

            var delta = 0d;
            for (var i = 0; i < vertexCount; i++)
            {
                delta += Math.Abs(next[i] - rank[i]);
            }

            iterationCount = iteration;
            (rank, next) = (next, rank);
            if (delta <= tolerance)
            {
                converged = true;
                break;
            }
        }

        var scores = new Dictionary<TVertex, double>(vertexCount, comparer);
        for (var i = 0; i < vertexCount; i++)
        {
            scores[vertices[i]] = rank[i];
        }

        return new PageRankResult<TVertex>(scores, iterationCount, converged);
    }

    private static CentralityMetricsResult<TVertex> ComputeCentrality<TVertex>(
        IReadOnlyList<TVertex> vertices,
        Func<TVertex, IEnumerable<TVertex>> neighborSelector,
        IEqualityComparer<TVertex> comparer,
        bool directed)
        where TVertex : notnull
    {
        var vertexCount = vertices.Count;
        var indexByVertex = vertices
            .Select((vertex, index) => (vertex, index))
            .ToDictionary(entry => entry.vertex, entry => entry.index, comparer);
        var neighbors = new List<int>[vertexCount];
        for (var i = 0; i < vertexCount; i++)
        {
            neighbors[i] = [];
        }

        for (var i = 0; i < vertexCount; i++)
        {
            foreach (var neighbor in neighborSelector(vertices[i]))
            {
                if (indexByVertex.TryGetValue(neighbor, out var neighborIndex))
                {
                    neighbors[i].Add(neighborIndex);
                }
            }
        }

        var closeness = new double[vertexCount];
        var betweenness = new double[vertexCount];

        for (var source = 0; source < vertexCount; source++)
        {
            var stack = new Stack<int>(vertexCount);
            var predecessors = new List<int>[vertexCount];
            var sigma = new double[vertexCount];
            var distance = new int[vertexCount];
            var dependency = new double[vertexCount];

            for (var i = 0; i < vertexCount; i++)
            {
                predecessors[i] = [];
                distance[i] = -1;
            }

            sigma[source] = 1d;
            distance[source] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(source);

            while (queue.Count > 0)
            {
                var vertex = queue.Dequeue();
                stack.Push(vertex);

                foreach (var neighbor in neighbors[vertex])
                {
                    if (distance[neighbor] < 0)
                    {
                        queue.Enqueue(neighbor);
                        distance[neighbor] = distance[vertex] + 1;
                    }

                    if (distance[neighbor] == distance[vertex] + 1)
                    {
                        sigma[neighbor] += sigma[vertex];
                        predecessors[neighbor].Add(vertex);
                    }
                }
            }

            var reachableCount = 0;
            var distanceSum = 0d;
            for (var i = 0; i < vertexCount; i++)
            {
                if (i == source || distance[i] < 0)
                {
                    continue;
                }

                reachableCount++;
                distanceSum += distance[i];
            }

            if (reachableCount > 0 && distanceSum > 0d)
            {
                var normalizedReachability = (double)reachableCount / Math.Max(1, vertexCount - 1);
                closeness[source] = normalizedReachability * (reachableCount / distanceSum);
            }
            else
            {
                closeness[source] = 0d;
            }

            while (stack.Count > 0)
            {
                var w = stack.Pop();
                foreach (var v in predecessors[w])
                {
                    if (sigma[w] > 0d)
                    {
                        dependency[v] += (sigma[v] / sigma[w]) * (1d + dependency[w]);
                    }
                }

                if (w != source)
                {
                    betweenness[w] += dependency[w];
                }
            }
        }

        if (!directed)
        {
            for (var i = 0; i < betweenness.Length; i++)
            {
                betweenness[i] /= 2d;
            }
        }

        var closenessByVertex = new Dictionary<TVertex, double>(vertexCount, comparer);
        var betweennessByVertex = new Dictionary<TVertex, double>(vertexCount, comparer);
        for (var i = 0; i < vertexCount; i++)
        {
            closenessByVertex[vertices[i]] = closeness[i];
            betweennessByVertex[vertices[i]] = betweenness[i];
        }

        return new CentralityMetricsResult<TVertex>(closenessByVertex, betweennessByVertex);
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
}
