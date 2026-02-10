using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.Matching;

/// <summary>
/// Matching algorithms for undirected graphs.
/// </summary>
public static class MatchingExtensions
{
    /// <summary>
    /// Computes a greedy maximal matching.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Matching result.</returns>
    public static MatchingResult<TVertex, TEdge> GreedyMaximalMatching<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var matchedSet = new HashSet<TVertex>(comparer);
        var matchedVertices = new List<TVertex>();
        var edges = new List<TEdge>();

        foreach (var edge in graph.Edges)
        {
            if (comparer.Equals(edge.Source, edge.Target))
            {
                continue;
            }

            if (matchedSet.Contains(edge.Source) || matchedSet.Contains(edge.Target))
            {
                continue;
            }

            edges.Add(edge);
            AddMatchedVertex(edge.Source);
            AddMatchedVertex(edge.Target);
        }

        return new MatchingResult<TVertex, TEdge>(edges, matchedVertices);

        void AddMatchedVertex(TVertex vertex)
        {
            if (matchedSet.Add(vertex))
            {
                matchedVertices.Add(vertex);
            }
        }
    }

    /// <summary>
    /// Computes a maximum bipartite matching using the Hopcroft-Karp algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="isLeftPartition">
    /// Predicate that returns <see langword="true"/> for vertices in the left partition.
    /// </param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Matching result.</returns>
    public static MatchingResult<TVertex, TEdge> HopcroftKarpMaximumBipartiteMatching<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, bool> isLeftPartition,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(isLeftPartition);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var leftVertices = orderedVertices.Where(isLeftPartition).ToArray();
        var leftSet = new HashSet<TVertex>(leftVertices, comparer);
        var adjacency = leftVertices.ToDictionary(vertex => vertex, _ => new List<AdjacentEdge<TVertex, TEdge>>(), comparer);

        foreach (var edge in graph.Edges.Select((edge, index) => new IndexedEdge<TEdge>(edge, index)))
        {
            var sourceIsLeft = leftSet.Contains(edge.Edge.Source);
            var targetIsLeft = leftSet.Contains(edge.Edge.Target);
            if (sourceIsLeft == targetIsLeft)
            {
                throw new ArgumentException(
                    "All edges must cross the two partitions defined by isLeftPartition.",
                    nameof(isLeftPartition));
            }

            var left = sourceIsLeft ? edge.Edge.Source : edge.Edge.Target;
            var right = sourceIsLeft ? edge.Edge.Target : edge.Edge.Source;
            adjacency[left].Add(new AdjacentEdge<TVertex, TEdge>(right, edge.Edge, edge.Index));
        }

        var pairLeft = new Dictionary<TVertex, TVertex>(comparer);
        var pairRight = new Dictionary<TVertex, TVertex>(comparer);
        var pairEdge = new Dictionary<TVertex, TEdge>(comparer);
        var distance = new Dictionary<TVertex, int>(comparer);

        while (BuildLayers())
        {
            foreach (var left in leftVertices)
            {
                if (!pairLeft.ContainsKey(left))
                {
                    FindAugmentingPath(left);
                }
            }
        }

        var edges = new List<TEdge>();
        var matchedVertices = new List<TVertex>();
        var matchedSet = new HashSet<TVertex>(comparer);

        foreach (var left in leftVertices)
        {
            if (!pairEdge.TryGetValue(left, out var edge))
            {
                continue;
            }

            edges.Add(edge);
            AddMatchedVertex(left);
            AddMatchedVertex(pairLeft[left]);
        }

        return new MatchingResult<TVertex, TEdge>(edges, matchedVertices);

        bool BuildLayers()
        {
            var queue = new Queue<TVertex>();
            foreach (var left in leftVertices)
            {
                if (pairLeft.ContainsKey(left))
                {
                    distance[left] = int.MaxValue;
                }
                else
                {
                    distance[left] = 0;
                    queue.Enqueue(left);
                }
            }

            var foundFreeRight = false;
            while (queue.Count > 0)
            {
                var left = queue.Dequeue();
                var leftDistance = distance[left];
                if (!adjacency.TryGetValue(left, out var neighbors))
                {
                    continue;
                }

                foreach (var adjacent in neighbors)
                {
                    if (!pairRight.TryGetValue(adjacent.Right, out var matchedLeft))
                    {
                        foundFreeRight = true;
                        continue;
                    }

                    if (!distance.TryGetValue(matchedLeft, out var matchedDistance) || matchedDistance != int.MaxValue)
                    {
                        continue;
                    }

                    distance[matchedLeft] = leftDistance + 1;
                    queue.Enqueue(matchedLeft);
                }
            }

            return foundFreeRight;
        }

        bool FindAugmentingPath(TVertex left)
        {
            if (!adjacency.TryGetValue(left, out var neighbors))
            {
                distance[left] = int.MaxValue;
                return false;
            }

            foreach (var adjacent in neighbors)
            {
                if (!pairRight.TryGetValue(adjacent.Right, out var matchedLeft) ||
                    (distance.TryGetValue(matchedLeft, out var matchedDistance) &&
                     matchedDistance == distance[left] + 1 &&
                     FindAugmentingPath(matchedLeft)))
                {
                    pairLeft[left] = adjacent.Right;
                    pairRight[adjacent.Right] = left;
                    pairEdge[left] = adjacent.Edge;
                    return true;
                }
            }

            distance[left] = int.MaxValue;
            return false;
        }

        void AddMatchedVertex(TVertex vertex)
        {
            if (matchedSet.Add(vertex))
            {
                matchedVertices.Add(vertex);
            }
        }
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

    private readonly record struct IndexedEdge<TEdge>(TEdge Edge, int Index);
    private readonly record struct AdjacentEdge<TVertex, TEdge>(TVertex Right, TEdge Edge, int Sequence);
}
