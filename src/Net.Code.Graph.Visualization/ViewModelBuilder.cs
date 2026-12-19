using System.Buffers.Binary;

namespace Net.Code.Graph.Visualization;

/// <summary>An edge that remembers its position in the source graph, so results map back to indices.</summary>
internal sealed record IndexedEdge<TVertex>(TVertex Source, TVertex Target, int Id, double Weight) : IEdge<TVertex>;

/// <summary>
/// The page's numbering of a graph: vertex <c>i</c> is <c>Vertices[i]</c> and edge <c>e</c> is <c>Edges[e]</c>. The page
/// and the live server share one instance, so the indices in a route answer match the page's data.
/// </summary>
internal sealed class IndexedGraph<TVertex>
    where TVertex : notnull
{
    public IndexedGraph(
        bool directed,
        IndexedEdge<TVertex>[] edges,
        UndirectedGraph<TVertex, IndexedEdge<TVertex>> undirected,
        DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>> digraph,
        Dictionary<TVertex, int> index,
        OverlayModel[]? overlays)
    {
        Directed = directed;
        Overlays = overlays;
        Edges = edges;
        Undirected = undirected;
        Digraph = digraph;
        Index = index;
    }

    public bool Directed { get; }

    public IndexedEdge<TVertex>[] Edges { get; }

    public IReadOnlyList<TVertex> Vertices => Undirected.Vertices;

    public UndirectedGraph<TVertex, IndexedEdge<TVertex>> Undirected { get; }

    public DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>> Digraph { get; }

    public Dictionary<TVertex, int> Index { get; }

    /// <summary>The overlays by index, checked against the graph; <see langword="null"/> when there are none.</summary>
    public OverlayModel[]? Overlays { get; }

    public bool HasNegativeWeight => Array.Exists(Edges, edge => edge.Weight < 0);
}

/// <summary>
/// Runs the library's algorithms on an indexed copy of the graph and packs the results for the page.
/// </summary>
internal static class ViewModelBuilder
{
    public static IndexedGraph<TVertex> Index<TVertex, TEdge>(
        IEnumerable<TVertex> sourceVertices,
        IEnumerable<TEdge> sourceEdges,
        IEqualityComparer<TVertex> comparer,
        bool directed,
        GraphViewOptions<TVertex, TEdge> options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(options.RouteVertexLimit, nameof(options));
        if (!Enum.IsDefined(options.Renderer))
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.Renderer, "Unknown renderer.");
        }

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
        var overlays = OverlayModels.Resolve(options.Overlays, edges, index, directed);
        return new(directed, indexed, undirected, digraph, index, overlays);
    }

    /// <summary>Builds the page data; a live page leaves routes to the server instead of precomputing them.</summary>
    public static ViewModel Build<TVertex, TEdge>(IndexedGraph<TVertex> graph, GraphViewOptions<TVertex, TEdge> options, bool live)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = graph.Vertices;
        var n = vertices.Count;
        var labelOf = options.VertexLabel ?? GraphView.FormatVertex;
        var labels = new string[n];
        for (var v = 0; v < n; v++)
        {
            labels[v] = labelOf(vertices[v]);
        }

        var indexed = graph.Edges;
        return new ViewModel(
            Title: options.Title,
            Renderer: ChooseRenderer(options.Renderer, n + indexed.Length, GraphViewOptions<TVertex, TEdge>.WebGLThreshold),
            Directed: graph.Directed,
            Weighted: options.EdgeWeight is not null,
            Labels: labels,
            EdgeSource: [.. indexed.Select(e => graph.Index[e.Source])],
            EdgeTarget: [.. indexed.Select(e => graph.Index[e.Target])],
            EdgeWeight: options.EdgeWeight is null ? null : [.. indexed.Select(e => e.Weight)],
            Analysis: Analyze(graph),
            Routes: live ? LiveRoutes(graph) : BuildRoutes(graph, options.RouteVertexLimit),
            Overlays: graph.Overlays);
    }

    private static string ChooseRenderer(GraphViewRenderer renderer, int size, int threshold) => renderer switch
    {
        GraphViewRenderer.Canvas => "canvas",
        GraphViewRenderer.WebGL => "webgl",
        _ => size >= threshold ? "webgl" : "canvas",
    };

    private static Analysis Analyze<TVertex>(IndexedGraph<TVertex> graph)
        where TVertex : notnull
    {
        var (digraph, undirected, index) = (graph.Digraph, graph.Undirected, graph.Index);
        var vertices = undirected.Vertices;
        var n = vertices.Count;

        // Weak components of the directed copy are the connected components of the undirected graph.
        var weak = digraph.WeaklyConnectedComponents();
        int[] components = [.. vertices.Select(weak.GetComponentIndex)];

        int[]? strong = null;
        int[]? layers = null;
        double[] pageRank;
        if (graph.Directed)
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

    private static Routes LiveRoutes<TVertex>(IndexedGraph<TVertex> graph)
        where TVertex : notnull =>
        RouteTrees.GlobalReason(graph) is { } reason ? new(false, reason, null, null, Live: true) : new(true, null, null, null, Live: true);

    private static Routes BuildRoutes<TVertex>(IndexedGraph<TVertex> graph, int limit)
        where TVertex : notnull
    {
        var vertices = graph.Vertices;
        if (vertices.Count > limit)
        {
            return new(false, $"Routes are precomputed for graphs of up to {limit} vertices; this one has {vertices.Count}.", null, null);
        }

        if (RouteTrees.GlobalReason(graph) is { } reason)
        {
            return new(false, reason, null, null);
        }

        var (digraph, undirected) = (graph.Digraph, graph.Undirected);
        if (!graph.Directed)
        {
            return PackRoutes(vertices, s => undirected.ShortestPaths(vertices[s], edge => edge.Weight));
        }

        if (!graph.HasNegativeWeight)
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
