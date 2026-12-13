using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Structure-analysis algorithms for undirected graphs.
/// </summary>
public static class UndirectedStructureAnalysisExtensions
{
    /// <summary>
    /// Finds the connected components: maximal groups of vertices joined by a path.
    /// </summary>
    /// <remarks>
    /// Components are ordered by their first vertex in insertion order; vertices inside a component are in breadth-first
    /// order. An isolated vertex is a component of its own. Runs in O(|V| + |E|).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The components.</returns>
    public static ConnectedComponentsResult<TVertex> ConnectedComponents<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (componentOf, components) = StructureCore.ConnectedComponents(topology);
        return StructureAnalysisExtensions.ToResult(topology, componentOf, components);
    }

    /// <summary>
    /// Computes articulation points and bridges in an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Connectivity analysis result.</returns>
    public static UndirectedConnectivityResult<TVertex, TEdge> AnalyzeConnectivity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (isArticulation, isBridge) = ConnectivityCore.Analyze(topology);

        var articulationPoints = new List<TVertex>();
        for (var v = 0; v < topology.VertexCount; v++)
        {
            if (isArticulation[v])
            {
                articulationPoints.Add(topology.Vertices[v]);
            }
        }

        var bridges = new List<TEdge>();
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            if (isBridge[e])
            {
                bridges.Add(topology.Edges[e]);
            }
        }

        return new UndirectedConnectivityResult<TVertex, TEdge>(articulationPoints, bridges);
    }

    /// <summary>
    /// Computes articulation points (cut vertices) in an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Articulation points.</returns>
    public static IReadOnlyList<TVertex> ArticulationPoints<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.AnalyzeConnectivity().ArticulationPoints;

    /// <summary>
    /// Computes bridge edges (cut edges) in an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Bridge edges.</returns>
    public static IReadOnlyList<TEdge> Bridges<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.AnalyzeConnectivity().Bridges;

    /// <summary>
    /// Computes Eulerian path/circuit existence and constructs a traversal when available.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Eulerian traversal analysis result.</returns>
    public static EulerianTraversalResult<TVertex, TEdge> EulerianTraversal<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = graph.VertexComparer;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var indexedEdges = graph.Edges.Select((edge, index) => new IndexedEdge<TEdge>(edge, index)).ToArray();

        if (indexedEdges.Length == 0)
        {
            var trivialPath = orderedVertices.Count > 0
                ? new[] { orderedVertices[0] }
                : Array.Empty<TVertex>();

            return new EulerianTraversalResult<TVertex, TEdge>(
                hasEulerianPath: true,
                hasEulerianCircuit: true,
                trivialPath,
                Array.Empty<TEdge>());
        }

        var adjacency = CreateVertexAdjacency(orderedVertices, comparer);
        var degrees = orderedVertices.ToDictionary(vertex => vertex, _ => 0, comparer);

        foreach (var indexedEdge in indexedEdges)
        {
            var edge = indexedEdge.Edge;

            if (comparer.Equals(edge.Source, edge.Target))
            {
                degrees[edge.Source] += 2;
                adjacency[edge.Source].Add(new AdjacentVertex<TVertex>(indexedEdge.Index, edge.Target));
                adjacency[edge.Source].Add(new AdjacentVertex<TVertex>(indexedEdge.Index, edge.Target));
                continue;
            }

            degrees[edge.Source]++;
            degrees[edge.Target]++;
            adjacency[edge.Source].Add(new AdjacentVertex<TVertex>(indexedEdge.Index, edge.Target));
            adjacency[edge.Target].Add(new AdjacentVertex<TVertex>(indexedEdge.Index, edge.Source));
        }

        if (!orderedVertices.Any(vertex => degrees[vertex] > 0))
        {
            var trivialPath = orderedVertices.Count > 0
                ? new[] { orderedVertices[0] }
                : Array.Empty<TVertex>();

            return new EulerianTraversalResult<TVertex, TEdge>(
                hasEulerianPath: true,
                hasEulerianCircuit: true,
                trivialPath,
                Array.Empty<TEdge>());
        }

        var startVertexForConnectivity = orderedVertices.First(vertex => degrees[vertex] > 0);
        if (!IsConnected(startVertexForConnectivity))
        {
            return NoEulerianTraversal();
        }

        var oddVertices = orderedVertices.Where(vertex => degrees[vertex] % 2 != 0).ToArray();
        var hasEulerianPath = oddVertices.Length is 0 or 2;
        var hasEulerianCircuit = oddVertices.Length == 0;
        if (!hasEulerianPath)
        {
            return NoEulerianTraversal();
        }

        var startVertex = oddVertices.Length == 2
            ? oddVertices[0]
            : startVertexForConnectivity;

        var usedEdge = new bool[indexedEdges.Length];
        var nextAdjacencyIndex = adjacency.Keys.ToDictionary(vertex => vertex, _ => 0, comparer);
        var stack = new Stack<TraversalFrame<TVertex>>();
        var reversedVertices = new List<TVertex>(indexedEdges.Length + 1);
        var reversedEdgeIndices = new List<int>(indexedEdges.Length);

        stack.Push(new TraversalFrame<TVertex>(startVertex, -1));
        while (stack.Count > 0)
        {
            var frame = stack.Peek();
            if (TryTakeNextUnusedEdge(frame.Vertex, out var nextVertex, out var edgeIndex))
            {
                usedEdge[edgeIndex] = true;
                stack.Push(new TraversalFrame<TVertex>(nextVertex, edgeIndex));
                continue;
            }

            stack.Pop();
            reversedVertices.Add(frame.Vertex);
            if (frame.IncomingEdgeIndex >= 0)
            {
                reversedEdgeIndices.Add(frame.IncomingEdgeIndex);
            }
        }

        if (reversedEdgeIndices.Count != indexedEdges.Length)
        {
            return NoEulerianTraversal();
        }

        reversedVertices.Reverse();
        reversedEdgeIndices.Reverse();
        var edgePath = reversedEdgeIndices
            .Select(index => indexedEdges[index].Edge)
            .ToArray();

        return new EulerianTraversalResult<TVertex, TEdge>(
            hasEulerianPath,
            hasEulerianCircuit,
            reversedVertices,
            edgePath);

        bool IsConnected(TVertex start)
        {
            var visited = new HashSet<TVertex>(comparer) { start };
            var queue = new Queue<TVertex>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var adjacent in adjacency[current])
                {
                    if (!visited.Add(adjacent.Vertex))
                    {
                        continue;
                    }

                    queue.Enqueue(adjacent.Vertex);
                }
            }

            foreach (var vertex in orderedVertices)
            {
                if (degrees[vertex] > 0 && !visited.Contains(vertex))
                {
                    return false;
                }
            }

            return true;
        }

        bool TryTakeNextUnusedEdge(TVertex vertex, out TVertex nextVertex, out int edgeIndex)
        {
            var edges = adjacency[vertex];
            var index = nextAdjacencyIndex[vertex];
            while (index < edges.Count)
            {
                var adjacent = edges[index];
                index++;
                if (usedEdge[adjacent.EdgeIndex])
                {
                    continue;
                }

                nextAdjacencyIndex[vertex] = index;
                nextVertex = adjacent.Vertex;
                edgeIndex = adjacent.EdgeIndex;
                return true;
            }

            nextAdjacencyIndex[vertex] = index;
            nextVertex = default!;
            edgeIndex = -1;
            return false;
        }

        EulerianTraversalResult<TVertex, TEdge> NoEulerianTraversal() =>
            new(
                hasEulerianPath: false,
                hasEulerianCircuit: false,
                Array.Empty<TVertex>(),
                Array.Empty<TEdge>());
    }

    /// <summary>
    /// Determines whether an undirected graph has an Eulerian path.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns><see langword="true"/> when an Eulerian path exists.</returns>
    public static bool HasEulerianPath<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.EulerianTraversal().HasEulerianPath;

    /// <summary>
    /// Determines whether an undirected graph has an Eulerian circuit.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns><see langword="true"/> when an Eulerian circuit exists.</returns>
    public static bool HasEulerianCircuit<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.EulerianTraversal().HasEulerianCircuit;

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

    private static Dictionary<TVertex, List<AdjacentVertex<TVertex>>> CreateVertexAdjacency<TVertex>(
        IEnumerable<TVertex> vertices,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
    {
        var adjacency = new Dictionary<TVertex, List<AdjacentVertex<TVertex>>>(comparer);
        foreach (var vertex in vertices)
        {
            adjacency[vertex] = [];
        }

        return adjacency;
    }

    private readonly record struct IndexedEdge<TEdge>(TEdge Edge, int Index);

    private readonly record struct AdjacentVertex<TVertex>(int EdgeIndex, TVertex Vertex);

    private readonly record struct TraversalFrame<TVertex>(TVertex Vertex, int IncomingEdgeIndex);
}
