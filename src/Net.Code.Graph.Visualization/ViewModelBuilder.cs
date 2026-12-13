using System.Buffers.Binary;

namespace Net.Code.Graph.Visualization;

/// <summary>
/// Runs the library's algorithms on an indexed copy of the graph and packs the results for the page.
/// </summary>
internal static class ViewModelBuilder
{
    /// <summary>An edge that remembers its position in the source graph, so results map back to indices.</summary>
    private sealed record IndexedEdge<TVertex>(TVertex Source, TVertex Target, int Id, double Weight) : IEdge<TVertex>;

    public static ViewModel Build<TVertex, TEdge>(
        IEnumerable<TVertex> sourceVertices,
        IEnumerable<TEdge> sourceEdges,
        IEqualityComparer<TVertex> comparer,
        bool directed,
        GraphViewOptions<TVertex, TEdge> options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(options.RouteVertexLimit, nameof(options));

        var edges = sourceEdges.ToArray();
        var indexed = new IndexedEdge<TVertex>[edges.Length];
        for (var i = 0; i < edges.Length; i++)
        {
            var weight = options.EdgeWeight?.Invoke(edges[i]) ?? 1d;
            if (!double.IsFinite(weight))
            {
                throw new ArgumentOutOfRangeException(nameof(options), weight, "Edge weights must be finite numbers.");
            }

            indexed[i] = new(edges[i].Source, edges[i].Target, i, weight);
        }

        var undirected = new UndirectedGraph<TVertex, IndexedEdge<TVertex>>(comparer);
        undirected.AddVertices(sourceVertices);
        undirected.AddEdges(indexed);
        var vertices = undirected.Vertices;
        var n = vertices.Count;

        var index = new Dictionary<TVertex, int>(n, comparer);
        for (var v = 0; v < n; v++)
        {
            index[vertices[v]] = v;
        }

        var digraph = new DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>>(n, indexed.Length, comparer);
        digraph.AddVertices(vertices);
        digraph.AddEdges(indexed);

        var labelOf = options.VertexLabel ?? GraphView.FormatVertex;
        var labels = new string[n];
        for (var v = 0; v < n; v++)
        {
            labels[v] = labelOf(vertices[v]);
        }

        var model = new ViewModel(
            Title: options.Title,
            Directed: directed,
            Weighted: options.EdgeWeight is not null,
            Labels: labels,
            EdgeSource: [.. indexed.Select(e => index[e.Source])],
            EdgeTarget: [.. indexed.Select(e => index[e.Target])],
            EdgeWeight: options.EdgeWeight is null ? null : [.. indexed.Select(e => e.Weight)],
            Analysis: Analyze(directed, digraph, undirected, index),
            Routes: BuildRoutes(directed, digraph, undirected, indexed, options.RouteVertexLimit));
        return model;
    }

    private static Analysis Analyze<TVertex>(
        bool directed,
        DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>> digraph,
        UndirectedGraph<TVertex, IndexedEdge<TVertex>> undirected,
        Dictionary<TVertex, int> index)
        where TVertex : notnull
    {
        var vertices = undirected.Vertices;
        var n = vertices.Count;

        // Weak components of the directed copy are the connected components of the undirected graph.
        var weak = digraph.WeaklyConnectedComponents();
        int[] components = [.. vertices.Select(weak.GetComponentIndex)];

        int[]? strong = null;
        int[]? layers = null;
        double[] pageRank;
        if (directed)
        {
            var scc = digraph.StronglyConnectedComponents();
            strong = [.. vertices.Select(scc.GetComponentIndex)];
            var ranks = digraph.PageRank();
            pageRank = [.. vertices.Select(ranks.GetScore)];

            var topological = digraph.TopologicalSort();
            if (!topological.HasCycle)
            {
                layers = new int[n];
                foreach (var vertex in topological.Order)
                {
                    var layer = layers[index[vertex]];
                    foreach (var edge in digraph.OutEdges(vertex))
                    {
                        ref var next = ref layers[index[edge.Target]];
                        next = Math.Max(next, layer + 1);
                    }
                }
            }
        }
        else
        {
            var ranks = undirected.PageRank();
            pageRank = [.. vertices.Select(ranks.GetScore)];
        }

        var tree = undirected.KruskalMinimumSpanningForest(edge => edge.Weight);
        // A vertex with a self-loop would need a colour different from its own, so no proper coloring exists.
        var hasSelfLoop = undirected.Edges.Any(edge => undirected.VertexComparer.Equals(edge.Source, edge.Target));
        var coloring = hasSelfLoop ? null : undirected.GreedyColoring();

        // Modularity needs non-negative weights; with a negative one, communities follow the edges alone.
        var communities = undirected.Edges.Any(edge => edge.Weight < 0)
            ? undirected.Louvain()
            : undirected.Louvain(edge => edge.Weight);

        return new Analysis(
            Components: components,
            ComponentCount: weak.ComponentCount,
            Strong: strong,
            PageRank: pageRank,
            CutVertices: [.. undirected.ArticulationPoints().Select(vertex => index[vertex])],
            Bridges: [.. undirected.Bridges().Select(edge => edge.Id)],
            Layers: layers,
            SpanningTree: [.. tree.Edges.Select(edge => edge.Id)],
            SpanningTreeWeight: tree.TotalWeight,
            Colors: coloring is null ? null : [.. vertices.Select(coloring.GetColor)],
            ColorCount: coloring?.ColorCount ?? 0,
            Communities: [.. vertices.Select(communities.CommunityOf)],
            CommunityCount: communities.Count,
            Modularity: communities.Modularity);
    }

    private static Routes BuildRoutes<TVertex>(
        bool directed,
        DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>> digraph,
        UndirectedGraph<TVertex, IndexedEdge<TVertex>> undirected,
        IndexedEdge<TVertex>[] edges,
        int limit)
        where TVertex : notnull
    {
        var vertices = undirected.Vertices;
        if (vertices.Count > limit)
        {
            return new(false, $"Routes are precomputed for graphs of up to {limit} vertices; this one has {vertices.Count}.", null, null);
        }

        var hasNegativeWeight = Array.Exists(edges, edge => edge.Weight < 0);
        if (!directed)
        {
            return hasNegativeWeight
                ? new(false, "Routes are not shown because an undirected graph with a negative weight has no shortest paths.", null, null)
                : PackRoutes(vertices, s => undirected.ShortestPaths(vertices[s], edge => edge.Weight));
        }

        if (!hasNegativeWeight)
        {
            return PackRoutes(vertices, s => digraph.ShortestPaths(vertices[s], edge => edge.Weight));
        }

        var trees = new Algorithms.ShortestPaths.ShortestPathResult<TVertex, IndexedEdge<TVertex>, double>[vertices.Count];
        for (var s = 0; s < trees.Length; s++)
        {
            var bellmanFord = digraph.BellmanFord(vertices[s], edge => edge.Weight);
            if (bellmanFord.HasNegativeCycle)
            {
                return new(false, "Routes are not shown because the graph has a negative cycle.", null, null);
            }

            trees[s] = bellmanFord.Paths;
        }

        return PackRoutes(vertices, s => trees[s]);
    }

    private static Routes PackRoutes<TVertex>(
        IReadOnlyList<TVertex> vertices,
        Func<int, Algorithms.ShortestPaths.ShortestPathResult<TVertex, IndexedEdge<TVertex>, double>> shortestPaths)
        where TVertex : notnull
    {
        var n = vertices.Count;
        var parents = new byte[n * n * sizeof(int)];
        var distances = new byte[n * n * sizeof(float)];
        for (var s = 0; s < n; s++)
        {
            var result = shortestPaths(s);
            for (var v = 0; v < n; v++)
            {
                var cell = (s * n) + v;
                var parent = -1;
                var distance = float.NaN;
                if (result.TryGetPath(vertices[v], out var path))
                {
                    distance = (float)path.Cost;
                    if (path.Edges.Count > 0)
                    {
                        parent = path.Edges[^1].Id;
                    }
                }

                BinaryPrimitives.WriteInt32LittleEndian(parents.AsSpan(cell * sizeof(int)), parent);
                BinaryPrimitives.WriteSingleLittleEndian(distances.AsSpan(cell * sizeof(float)), distance);
            }
        }

        return new(true, null, Convert.ToBase64String(parents), Convert.ToBase64String(distances));
    }
}
