using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Flow;

namespace Net.Code.Graph.Algorithms.Resilience;

/// <summary>
/// Connectivity resilience metrics for undirected graphs.
/// </summary>
public static class ResilienceExtensions
{
    /// <summary>
    /// Computes edge and vertex connectivity baselines for an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Connectivity resilience result.</returns>
    public static ConnectivityResilienceResult<TVertex> ConnectivityResilience<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = vertexComparer ?? EqualityComparer<TVertex>.Default;
        var vertices = GetOrderedVertices(graph, comparer);
        if (vertices.Count <= 1)
        {
            return new ConnectivityResilienceResult<TVertex>(
                isConnected: true,
                edgeConnectivity: 0,
                vertexConnectivity: 0);
        }

        if (!IsConnected(graph, vertices, comparer))
        {
            return new ConnectivityResilienceResult<TVertex>(
                isConnected: false,
                edgeConnectivity: 0,
                vertexConnectivity: 0);
        }

        var minDegree = ComputeMinimumDegree(graph, vertices, comparer);
        var edgeConnectivity = ComputeEdgeConnectivity(graph, vertices, comparer);
        var vertexConnectivity = ComputeVertexConnectivity(graph, vertices, comparer);

        edgeConnectivity = Math.Min(edgeConnectivity, minDegree);
        vertexConnectivity = Math.Min(vertexConnectivity, minDegree);

        return new ConnectivityResilienceResult<TVertex>(
            isConnected: true,
            edgeConnectivity,
            vertexConnectivity);
    }

    /// <summary>
    /// Computes global edge connectivity.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Edge connectivity value.</returns>
    public static int EdgeConnectivity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.ConnectivityResilience(vertexComparer).EdgeConnectivity;

    /// <summary>
    /// Computes global vertex connectivity.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Vertex connectivity value.</returns>
    public static int VertexConnectivity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEqualityComparer<TVertex>? vertexComparer = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.ConnectivityResilience(vertexComparer).VertexConnectivity;

    private static int ComputeEdgeConnectivity<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IReadOnlyList<TVertex> vertices,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var indexByVertex = vertices
            .Select((vertex, index) => (vertex, index))
            .ToDictionary(entry => entry.vertex, entry => entry.index, comparer);

        var best = int.MaxValue;
        for (var sourceIndex = 0; sourceIndex < vertices.Count; sourceIndex++)
        {
            for (var targetIndex = sourceIndex + 1; targetIndex < vertices.Count; targetIndex++)
            {
                var flowGraph = Graph.CreateDirected<int, CapacityEdge>();
                for (var i = 0; i < vertices.Count; i++)
                {
                    flowGraph.AddVertex(i);
                }

                foreach (var edge in graph.Edges)
                {
                    if (comparer.Equals(edge.Source, edge.Target))
                    {
                        continue;
                    }

                    var source = indexByVertex[edge.Source];
                    var target = indexByVertex[edge.Target];
                    flowGraph.AddEdge(new CapacityEdge(source, target, 1d));
                    flowGraph.AddEdge(new CapacityEdge(target, source, 1d));
                }

                var flow = flowGraph.EdmondsKarpMaxFlow(
                    sourceIndex,
                    targetIndex,
                    edge => edge.Capacity);
                best = Math.Min(best, ToInt(flow.MaxFlow));
                if (best == 0)
                {
                    return 0;
                }
            }
        }

        return best == int.MaxValue ? 0 : best;
    }

    private static int ComputeVertexConnectivity<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IReadOnlyList<TVertex> vertices,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        if (vertices.Count == 2)
        {
            return 1;
        }

        var indexByVertex = vertices
            .Select((vertex, index) => (vertex, index))
            .ToDictionary(entry => entry.vertex, entry => entry.index, comparer);
        var upperBound = vertices.Count + graph.EdgeCount + 1;
        var best = int.MaxValue;

        for (var sourceIndex = 0; sourceIndex < vertices.Count; sourceIndex++)
        {
            for (var targetIndex = sourceIndex + 1; targetIndex < vertices.Count; targetIndex++)
            {
                var flowGraph = Graph.CreateDirected<int, CapacityEdge>();
                for (var i = 0; i < vertices.Count; i++)
                {
                    var inNode = VertexIn(i);
                    var outNode = VertexOut(i);
                    flowGraph.AddVertex(inNode);
                    flowGraph.AddVertex(outNode);
                    var capacity = i == sourceIndex || i == targetIndex ? upperBound : 1d;
                    flowGraph.AddEdge(new CapacityEdge(inNode, outNode, capacity));
                }

                foreach (var edge in graph.Edges)
                {
                    if (comparer.Equals(edge.Source, edge.Target))
                    {
                        continue;
                    }

                    var left = indexByVertex[edge.Source];
                    var right = indexByVertex[edge.Target];
                    flowGraph.AddEdge(new CapacityEdge(VertexOut(left), VertexIn(right), upperBound));
                    flowGraph.AddEdge(new CapacityEdge(VertexOut(right), VertexIn(left), upperBound));
                }

                var flow = flowGraph.EdmondsKarpMaxFlow(
                    VertexOut(sourceIndex),
                    VertexIn(targetIndex),
                    edge => edge.Capacity);
                best = Math.Min(best, ToInt(flow.MaxFlow));
                if (best == 0)
                {
                    return 0;
                }
            }
        }

        return best == int.MaxValue ? 0 : best;
    }

    private static int VertexIn(int vertexIndex) => vertexIndex * 2;

    private static int VertexOut(int vertexIndex) => (vertexIndex * 2) + 1;

    private static int ToInt(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

    private static bool IsConnected<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IReadOnlyList<TVertex> vertices,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        if (vertices.Count == 0)
        {
            return true;
        }

        var visited = new HashSet<TVertex>(comparer) { vertices[0] };
        var queue = new Queue<TVertex>();
        queue.Enqueue(vertices[0]);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var edge in graph.AdjacentEdges(current))
            {
                var neighbor = comparer.Equals(edge.Source, current) ? edge.Target : edge.Source;
                if (visited.Add(neighbor))
                {
                    queue.Enqueue(neighbor);
                }
            }
        }

        return visited.Count == vertices.Count;
    }

    private static int ComputeMinimumDegree<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IReadOnlyList<TVertex> vertices,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var degrees = vertices.ToDictionary(vertex => vertex, _ => 0, comparer);
        foreach (var edge in graph.Edges)
        {
            if (comparer.Equals(edge.Source, edge.Target))
            {
                degrees[edge.Source] += 2;
                continue;
            }

            degrees[edge.Source]++;
            degrees[edge.Target]++;
        }

        return degrees.Count == 0 ? 0 : degrees.Values.Min();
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

    private readonly record struct CapacityEdge(int Source, int Target, double Capacity) : IEdge<int>;
}
