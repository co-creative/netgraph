namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>Builds graphs from a <see cref="GraphShape"/> and answers questions about them by brute force.</summary>
internal static class ShapeGraphs
{
    public static DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> Directed<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var random = new Random(shape.Seed);
        var graph = Graph.CreateDirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
        foreach (var id in shape.IsolatedFirst)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        foreach (var (source, target, weight) in shape.Edges)
        {
            graph.AddEdge(new WEdge<TVertex>(kind.Map(source, random), kind.Map(target, random), weight));
        }

        for (var id = 0; id < shape.VertexCount; id++)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        return graph;
    }

    public static UndirectedGraph<TVertex, WEdge<TVertex>> Undirected<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var random = new Random(shape.Seed);
        var graph = Graph.CreateUndirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
        foreach (var id in shape.IsolatedFirst)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        foreach (var (source, target, weight) in shape.Edges)
        {
            graph.AddEdge(new WEdge<TVertex>(kind.Map(source, random), kind.Map(target, random), weight));
        }

        for (var id = 0; id < shape.VertexCount; id++)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        return graph;
    }

    /// <summary>
    /// Whether a path of at least one edge leads from each vertex to each other vertex, by a breadth-first search from
    /// every vertex. Vertex indexes follow <c>graph.Vertices</c>.
    /// </summary>
    public static bool[,] Reachability<TVertex, TEdge>(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = graph.Vertices.ToList();
        var index = new Dictionary<TVertex, int>(graph.VertexComparer);
        for (var i = 0; i < vertices.Count; i++)
        {
            index[vertices[i]] = i;
        }

        var reach = new bool[vertices.Count, vertices.Count];
        for (var start = 0; start < vertices.Count; start++)
        {
            var queue = new Queue<int>([start]);
            while (queue.Count > 0)
            {
                var u = queue.Dequeue();
                foreach (var edge in graph.OutEdges(vertices[u]))
                {
                    var v = index[edge.Target];
                    if (!reach[start, v])
                    {
                        reach[start, v] = true;
                        queue.Enqueue(v);
                    }
                }
            }
        }

        return reach;
    }
}
