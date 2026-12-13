using System.Buffers.Binary;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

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

        DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>>? digraph = null;
        if (directed)
        {
            digraph = new DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>>(n, indexed.Length, comparer);
            digraph.AddVertices(vertices);
            digraph.AddEdges(indexed);
        }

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
            EdgeLabels: options.EdgeLabel is null ? null : [.. edges.Select(options.EdgeLabel)],
            Analysis: Analyze(digraph, undirected, index),
            Routes: n > options.RouteVertexLimit
                ? new(false, $"Routes are precomputed for graphs of up to {options.RouteVertexLimit} vertices; this one has {n}.", null, null)
                : digraph is not null ? BuildRoutes(digraph, vertices) : BuildRoutes(undirected, vertices));
        return model;
    }

    private static Analysis Analyze<TVertex>(
        DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>>? digraph,
        UndirectedGraph<TVertex, IndexedEdge<TVertex>> undirected,
        Dictionary<TVertex, int> index)
        where TVertex : notnull
    {
        var vertices = undirected.Vertices;
        var n = vertices.Count;

        var components = new int[n];
        Array.Fill(components, -1);
        var componentCount = 0;
        for (var v = 0; v < n; v++)
        {
            if (components[v] >= 0)
            {
                continue;
            }

            foreach (var reached in undirected.BreadthFirst(vertices[v]))
            {
                components[index[reached]] = componentCount;
            }

            componentCount++;
        }

        int[]? strong = null;
        int[]? layers = null;
        double[] pageRank;
        if (digraph is not null)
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
        var coloring = undirected.GreedyColoring();

        return new Analysis(
            Components: components,
            ComponentCount: componentCount,
            Strong: strong,
            PageRank: pageRank,
            CutVertices: [.. undirected.ArticulationPoints().Select(vertex => index[vertex])],
            Bridges: [.. undirected.Bridges().Select(edge => edge.Id)],
            Layers: layers,
            SpanningTree: [.. tree.Edges.Select(edge => edge.Id)],
            SpanningTreeWeight: tree.TotalWeight,
            Colors: [.. vertices.Select(coloring.GetColor)],
            ColorCount: coloring.ColorCount);
    }

    private static Routes BuildRoutes<TVertex>(
        DirectedAdjacencyGraph<TVertex, IndexedEdge<TVertex>> graph,
        IReadOnlyList<TVertex> vertices)
        where TVertex : notnull =>
        PackRoutes(vertices, source => graph.ShortestPaths(source, edge => edge.Weight), source => graph.BellmanFord(source, edge => edge.Weight));

    private static Routes BuildRoutes<TVertex>(
        UndirectedGraph<TVertex, IndexedEdge<TVertex>> graph,
        IReadOnlyList<TVertex> vertices)
        where TVertex : notnull =>
        PackRoutes(vertices, source => graph.ShortestPaths(source, edge => edge.Weight), fallback: null);

    private static Routes PackRoutes<TVertex>(
        IReadOnlyList<TVertex> vertices,
        Func<TVertex, Algorithms.ShortestPaths.ShortestPathResult<TVertex, IndexedEdge<TVertex>, double>> dijkstra,
        Func<TVertex, Algorithms.ShortestPaths.BellmanFordResult<TVertex, IndexedEdge<TVertex>, double>>? fallback)
        where TVertex : notnull
    {
        var n = vertices.Count;
        var parents = new byte[n * n * sizeof(int)];
        var distances = new byte[n * n * sizeof(float)];
        for (var s = 0; s < n; s++)
        {
            Algorithms.ShortestPaths.ShortestPathResult<TVertex, IndexedEdge<TVertex>, double> result;
            try
            {
                result = dijkstra(vertices[s]);
            }
            catch (ArgumentOutOfRangeException) when (fallback is not null)
            {
                var bellmanFord = fallback(vertices[s]);
                if (bellmanFord.HasNegativeCycle)
                {
                    return new(false, "Routes are not shown because the graph has a negative cycle.", null, null);
                }

                result = bellmanFord.Paths;
            }
            catch (ArgumentOutOfRangeException)
            {
                return new(false, "Routes are not shown because an undirected graph with a negative weight has no shortest paths.", null, null);
            }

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
