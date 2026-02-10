using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.SpanningTrees;

/// <summary>
/// Minimum spanning tree algorithms for undirected graphs.
/// </summary>
public static class MinimumSpanningTreeExtensions
{
    /// <summary>
    /// Computes a minimum spanning forest using Kruskal's algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Gets the weight for each edge.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Minimum spanning forest result.</returns>
    public static MinimumSpanningForestResult<TVertex, TEdge> KruskalMinimumSpanningForest<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weightSelector);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var sets = new DisjointSet<TVertex>(orderedVertices, comparer);

        var weightedEdges = graph.Edges
            .Select((edge, index) =>
            {
                var weight = weightSelector(edge);
                EnsureFinite(weight, nameof(weightSelector));
                return new WeightedEdge<TEdge>(edge, weight, index);
            })
            .OrderBy(weightedEdge => weightedEdge.Weight)
            .ThenBy(weightedEdge => weightedEdge.Sequence)
            .ToArray();

        var selectedEdges = new List<TEdge>(Math.Max(0, orderedVertices.Count - 1));
        double totalWeight = 0d;

        foreach (var weightedEdge in weightedEdges)
        {
            var edge = weightedEdge.Edge;
            if (!sets.Union(edge.Source, edge.Target))
            {
                continue;
            }

            selectedEdges.Add(edge);
            totalWeight += weightedEdge.Weight;
        }

        return new MinimumSpanningForestResult<TVertex, TEdge>(
            selectedEdges,
            totalWeight,
            sets.CountDistinctRoots(),
            orderedVertices.Count);
    }

    /// <summary>
    /// Computes a minimum spanning forest using Prim's algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weightSelector">Gets the weight for each edge.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Minimum spanning forest result.</returns>
    public static MinimumSpanningForestResult<TVertex, TEdge> PrimMinimumSpanningForest<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weightSelector);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var adjacency = CreateAdjacency(graph, weightSelector, comparer);
        var visited = new HashSet<TVertex>(comparer);
        var selectedEdges = new List<TEdge>(Math.Max(0, orderedVertices.Count - 1));
        var queue = new PriorityQueue<CandidateEdge<TVertex, TEdge>, (double Weight, int Sequence)>();
        double totalWeight = 0d;
        var componentCount = 0;

        foreach (var root in orderedVertices)
        {
            if (!visited.Add(root))
            {
                continue;
            }

            componentCount++;
            EnqueueCandidates(root);

            while (queue.Count > 0)
            {
                if (!queue.TryDequeue(out var candidate, out _))
                {
                    break;
                }

                if (visited.Contains(candidate.Target))
                {
                    continue;
                }

                visited.Add(candidate.Target);
                selectedEdges.Add(candidate.Edge);
                totalWeight += candidate.Weight;
                EnqueueCandidates(candidate.Target);
            }
        }

        return new MinimumSpanningForestResult<TVertex, TEdge>(
            selectedEdges,
            totalWeight,
            componentCount,
            orderedVertices.Count);

        void EnqueueCandidates(TVertex vertex)
        {
            if (!adjacency.TryGetValue(vertex, out var edges))
            {
                return;
            }

            foreach (var adjacent in edges)
            {
                if (visited.Contains(adjacent.Target))
                {
                    continue;
                }

                queue.Enqueue(
                    new CandidateEdge<TVertex, TEdge>(
                        adjacent.Edge,
                        adjacent.Target,
                        adjacent.Weight),
                    (adjacent.Weight, adjacent.Sequence));
            }
        }
    }

    private static Dictionary<TVertex, List<AdjacentEdge<TVertex, TEdge>>> CreateAdjacency<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var adjacency = new Dictionary<TVertex, List<AdjacentEdge<TVertex, TEdge>>>(comparer);
        var index = 0;
        foreach (var edge in graph.Edges)
        {
            var weight = weightSelector(edge);
            EnsureFinite(weight, nameof(weightSelector));

            if (!adjacency.TryGetValue(edge.Source, out var sourceEdges))
            {
                sourceEdges = [];
                adjacency[edge.Source] = sourceEdges;
            }

            sourceEdges.Add(new AdjacentEdge<TVertex, TEdge>(edge, edge.Target, weight, index));

            if (!comparer.Equals(edge.Source, edge.Target))
            {
                if (!adjacency.TryGetValue(edge.Target, out var targetEdges))
                {
                    targetEdges = [];
                    adjacency[edge.Target] = targetEdges;
                }

                targetEdges.Add(new AdjacentEdge<TVertex, TEdge>(edge, edge.Source, weight, index));
            }

            index++;
        }

        return adjacency;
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

    private static void EnsureFinite(double weight, string parameterName)
    {
        if (double.IsNaN(weight) || double.IsInfinity(weight))
        {
            throw new ArgumentOutOfRangeException(parameterName, "Edge weights must be finite numbers.");
        }
    }

    private readonly record struct WeightedEdge<TEdge>(TEdge Edge, double Weight, int Sequence);
    private readonly record struct AdjacentEdge<TVertex, TEdge>(TEdge Edge, TVertex Target, double Weight, int Sequence);
    private readonly record struct CandidateEdge<TVertex, TEdge>(TEdge Edge, TVertex Target, double Weight);

    private sealed class DisjointSet<TVertex>
        where TVertex : notnull
    {
        private readonly Dictionary<TVertex, int> _indexByVertex;
        private readonly int[] _parent;
        private readonly byte[] _rank;

        public DisjointSet(IReadOnlyList<TVertex> vertices, IEqualityComparer<TVertex> comparer)
        {
            _indexByVertex = new Dictionary<TVertex, int>(vertices.Count, comparer);
            _parent = new int[vertices.Count];
            _rank = new byte[vertices.Count];

            for (var i = 0; i < vertices.Count; i++)
            {
                _indexByVertex[vertices[i]] = i;
                _parent[i] = i;
            }
        }

        public bool Union(TVertex left, TVertex right)
        {
            var leftRoot = Find(GetVertexIndex(left));
            var rightRoot = Find(GetVertexIndex(right));
            if (leftRoot == rightRoot)
            {
                return false;
            }

            if (_rank[leftRoot] < _rank[rightRoot])
            {
                _parent[leftRoot] = rightRoot;
            }
            else if (_rank[leftRoot] > _rank[rightRoot])
            {
                _parent[rightRoot] = leftRoot;
            }
            else
            {
                _parent[rightRoot] = leftRoot;
                _rank[leftRoot]++;
            }

            return true;
        }

        public int CountDistinctRoots()
        {
            var roots = new HashSet<int>();
            for (var i = 0; i < _parent.Length; i++)
            {
                roots.Add(Find(i));
            }

            return roots.Count;
        }

        private int GetVertexIndex(TVertex vertex)
        {
            if (_indexByVertex.TryGetValue(vertex, out var index))
            {
                return index;
            }

            throw new KeyNotFoundException("Vertex not found in disjoint set.");
        }

        private int Find(int index)
        {
            if (_parent[index] != index)
            {
                _parent[index] = Find(_parent[index]);
            }

            return _parent[index];
        }
    }
}
