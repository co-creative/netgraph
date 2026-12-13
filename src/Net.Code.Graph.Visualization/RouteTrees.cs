using System.Buffers.Binary;

namespace Net.Code.Graph.Visualization;

/// <summary>Answers route questions about a graph one source vertex at a time, by vertex index.</summary>
internal interface IRouteSource
{
    /// <summary>Gets the number of vertices; valid sources are <c>0</c> to <c>VertexCount - 1</c>.</summary>
    int VertexCount { get; }

    /// <summary>Computes the shortest-path tree of one source, encoded as one row of the page's route data.</summary>
    Routes TreeFrom(int source);
}

/// <summary>Shortest-path trees computed on demand with the library, for the live view.</summary>
internal static class RouteTrees
{
    /// <summary>The reason no source has routes, or <see langword="null"/> when routes can exist.</summary>
    public static string? GlobalReason<TVertex>(IndexedGraph<TVertex> graph)
        where TVertex : notnull =>
        !graph.Directed && graph.HasNegativeWeight
            ? "Routes are not shown because an undirected graph with a negative weight has no shortest paths."
            : null;

    /// <summary>
    /// Computes the tree of one source: Dijkstra, or Bellman-Ford when a directed graph has a negative weight. The
    /// distances come from the library. The parent edges are rebuilt in O(V + E) by a breadth-first search over the
    /// edges that lie on a shortest path, so a request never costs more than the search itself.
    /// </summary>
    public static Routes TreeFrom<TVertex>(IndexedGraph<TVertex> graph, int source)
        where TVertex : notnull
    {
        var vertices = graph.Vertices;
        ArgumentOutOfRangeException.ThrowIfNegative(source);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(source, vertices.Count);
        if (GlobalReason(graph) is { } reason)
        {
            return new(false, reason, null, null, Live: true);
        }

        Algorithms.ShortestPaths.ShortestPathResult<TVertex, IndexedEdge<TVertex>, double> result;
        if (!graph.Directed)
        {
            result = graph.Undirected.ShortestPaths(vertices[source], edge => edge.Weight);
        }
        else if (!graph.HasNegativeWeight)
        {
            result = graph.Digraph.ShortestPaths(vertices[source], edge => edge.Weight);
        }
        else
        {
            var bellmanFord = graph.Digraph.BellmanFord(vertices[source], edge => edge.Weight);
            if (bellmanFord.HasNegativeCycle)
            {
                return new(false, "Routes from this vertex are not shown because a negative cycle can be reached from it.", null, null, Live: true);
            }

            result = bellmanFord.Paths;
        }

        var n = vertices.Count;
        var distance = new double[n];
        var reached = new bool[n];
        for (var v = 0; v < n; v++)
        {
            reached[v] = result.TryGetDistance(vertices[v], out distance[v]);
        }

        var parent = TightTree(graph, source, distance, reached);
        for (var v = 0; v < n; v++)
        {
            if (reached[v] && v != source && parent[v] < 0)
            {
                // Not expected: every reached vertex has a tight edge on its way from the source. Fall back to the path
                // the library reports, so the answer stays correct even if rounding made an edge look loose.
                AdoptPath(graph, result, v, parent);
            }
        }

        var parents = new byte[n * sizeof(int)];
        var distances = new byte[n * sizeof(float)];
        for (var v = 0; v < n; v++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(parents.AsSpan(v * sizeof(int)), parent[v]);
            BinaryPrimitives.WriteSingleLittleEndian(distances.AsSpan(v * sizeof(float)), reached[v] ? (float)distance[v] : float.NaN);
        }

        return new(true, null, Convert.ToBase64String(parents), Convert.ToBase64String(distances), Live: true);
    }

    /// <summary>
    /// A breadth-first search from the source over tight edges, those with <c>d(u) + w = d(v)</c>. Each tight edge
    /// ends a shortest path, so every tree path is a shortest path, and discovery order rules out parent cycles even
    /// when zero-weight cycles make several edges tight.
    /// </summary>
    private static int[] TightTree<TVertex>(IndexedGraph<TVertex> graph, int source, double[] distance, bool[] reached)
        where TVertex : notnull
    {
        var n = distance.Length;
        var parent = new int[n];
        Array.Fill(parent, -1);
        var seen = new bool[n];
        var queue = new Queue<int>();
        seen[source] = true;
        queue.Enqueue(source);
        while (queue.TryDequeue(out var u))
        {
            var vertex = graph.Vertices[u];
            var edges = graph.Directed ? graph.Digraph.OutEdges(vertex) : graph.Undirected.AdjacentEdges(vertex);
            foreach (var edge in edges)
            {
                var v = graph.Index[graph.Undirected.VertexComparer.Equals(edge.Source, vertex) ? edge.Target : edge.Source];
                if (seen[v] || !reached[v] || distance[u] + edge.Weight != distance[v])
                {
                    continue;
                }

                seen[v] = true;
                parent[v] = edge.Id;
                queue.Enqueue(v);
            }
        }

        return parent;
    }

    private static void AdoptPath<TVertex>(
        IndexedGraph<TVertex> graph,
        Algorithms.ShortestPaths.ShortestPathResult<TVertex, IndexedEdge<TVertex>, double> result,
        int target,
        int[] parent)
        where TVertex : notnull
    {
        if (!result.TryGetPath(graph.Vertices[target], out var path))
        {
            return;
        }

        for (var i = 0; i < path.Edges.Count; i++)
        {
            parent[graph.Index[path.Vertices[i + 1]]] = path.Edges[i].Id;
        }
    }
}

/// <summary>
/// The live route source for one indexed graph. Requests arrive on several connections at once; the graph builds some
/// of its indexes on first use, so trees are computed one at a time.
/// </summary>
internal sealed class LiveRouteSource<TVertex>(IndexedGraph<TVertex> graph) : IRouteSource
    where TVertex : notnull
{
    private readonly Lock _gate = new();

    public int VertexCount => graph.Vertices.Count;

    public Routes TreeFrom(int source)
    {
        lock (_gate)
        {
            return RouteTrees.TreeFrom(graph, source);
        }
    }
}
