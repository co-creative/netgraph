using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.Structure;

/// <summary>
/// Structure-analysis algorithms for directed graphs.
/// </summary>
public static class StructureAnalysisExtensions
{
    /// <summary>
    /// Computes a topological ordering for a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Topological sort result, including cycle information when present.</returns>
    public static TopologicalSortResult<TVertex> TopologicalSort<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var inDegree = new Dictionary<TVertex, int>(orderedVertices.Count, comparer);
        foreach (var vertex in orderedVertices)
        {
            inDegree[vertex] = 0;
        }

        foreach (var edge in graph.Edges)
        {
            inDegree[edge.Target] = inDegree[edge.Target] + 1;
        }

        var queue = new Queue<TVertex>();
        foreach (var vertex in orderedVertices)
        {
            if (inDegree[vertex] == 0)
            {
                queue.Enqueue(vertex);
            }
        }

        var order = new List<TVertex>(orderedVertices.Count);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            order.Add(current);

            foreach (var edge in graph.OutEdges(current))
            {
                var target = edge.Target;
                var nextInDegree = inDegree[target] - 1;
                inDegree[target] = nextInDegree;
                if (nextInDegree == 0)
                {
                    queue.Enqueue(target);
                }
            }
        }

        if (order.Count == orderedVertices.Count)
        {
            return new TopologicalSortResult<TVertex>(order, Array.Empty<TVertex>());
        }

        var cycleVertices = orderedVertices.Where(vertex => inDegree[vertex] > 0).ToArray();
        return new TopologicalSortResult<TVertex>(order, cycleVertices);
    }

    /// <summary>
    /// Computes weakly connected components by treating directed edges as undirected.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Weakly connected components result.</returns>
    public static ConnectedComponentsResult<TVertex> WeaklyConnectedComponents<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var adjacency = CreateVertexAdjacency(orderedVertices, comparer);

        foreach (var edge in graph.Edges)
        {
            adjacency[edge.Source].Add(edge.Target);
            if (!comparer.Equals(edge.Source, edge.Target))
            {
                adjacency[edge.Target].Add(edge.Source);
            }
        }

        var visited = new HashSet<TVertex>(comparer);
        var components = new List<IReadOnlyList<TVertex>>();
        var componentByVertex = new Dictionary<TVertex, int>(comparer);

        foreach (var root in orderedVertices)
        {
            if (!visited.Add(root))
            {
                continue;
            }

            var queue = new Queue<TVertex>();
            var component = new List<TVertex>();
            queue.Enqueue(root);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                componentByVertex[current] = components.Count;
                component.Add(current);

                foreach (var neighbor in adjacency[current])
                {
                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            components.Add(component);
        }

        return new ConnectedComponentsResult<TVertex>(components, componentByVertex);
    }

    /// <summary>
    /// Computes strongly connected components using Kosaraju's algorithm.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Strongly connected components result.</returns>
    public static ConnectedComponentsResult<TVertex> StronglyConnectedComponents<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var reverseAdjacency = CreateVertexAdjacency(orderedVertices, comparer);

        foreach (var edge in graph.Edges)
        {
            reverseAdjacency[edge.Target].Add(edge.Source);
        }

        var visited = new HashSet<TVertex>(comparer);
        var finishOrder = new List<TVertex>(orderedVertices.Count);

        foreach (var vertex in orderedVertices)
        {
            VisitDepthFirst(vertex);
        }

        visited.Clear();
        var components = new List<IReadOnlyList<TVertex>>();
        var componentByVertex = new Dictionary<TVertex, int>(comparer);

        for (var i = finishOrder.Count - 1; i >= 0; i--)
        {
            var root = finishOrder[i];
            if (visited.Contains(root))
            {
                continue;
            }

            var component = new List<TVertex>();
            CollectComponent(root, component, components.Count);
            components.Add(component);
        }

        return new ConnectedComponentsResult<TVertex>(components, componentByVertex);

        void VisitDepthFirst(TVertex vertex)
        {
            if (!visited.Add(vertex))
            {
                return;
            }

            foreach (var edge in graph.OutEdges(vertex))
            {
                VisitDepthFirst(edge.Target);
            }

            finishOrder.Add(vertex);
        }

        void CollectComponent(TVertex vertex, List<TVertex> component, int componentIndex)
        {
            visited.Add(vertex);
            componentByVertex[vertex] = componentIndex;
            component.Add(vertex);

            foreach (var predecessor in reverseAdjacency[vertex])
            {
                if (!visited.Contains(predecessor))
                {
                    CollectComponent(predecessor, component, componentIndex);
                }
            }
        }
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

    private static Dictionary<TVertex, List<TVertex>> CreateVertexAdjacency<TVertex>(
        IEnumerable<TVertex> vertices,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
    {
        var adjacency = new Dictionary<TVertex, List<TVertex>>(comparer);
        foreach (var vertex in vertices)
        {
            adjacency[vertex] = [];
        }

        return adjacency;
    }
}
