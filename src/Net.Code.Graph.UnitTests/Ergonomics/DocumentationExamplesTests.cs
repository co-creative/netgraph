using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Msagl;
using Net.Code.Graph.Serialization.Dot;
using Net.Code.Graph.Serialization.GraphMl;

namespace Net.Code.Graph.UnitTests.Ergonomics;

public sealed class DocumentationExamplesTests
{
    private readonly record struct LabeledVertex(string Id, string Label);

    private sealed class LabeledEdge(LabeledVertex source, LabeledVertex target, string kind) : IEdge<LabeledVertex>
    {
        public LabeledVertex Source { get; } = source;

        public LabeledVertex Target { get; } = target;

        public string Kind { get; } = kind;
    }

    private sealed class FakeMsaglGraph
    {
        public bool IsDirected { get; set; }

        public Dictionary<string, string?> Nodes { get; } = new(StringComparer.Ordinal);

        public List<(string SourceId, string TargetId)> Edges { get; } = [];
    }

    private sealed class FakeMsaglAdapter :
        IMsaglExportAdapter<FakeMsaglGraph>,
        IMsaglImportAdapter<FakeMsaglGraph>
    {
        public FakeMsaglGraph CreateGraph(bool directed) => new() { IsDirected = directed };

        public void AddNode(FakeMsaglGraph graph, string id, string? label) => graph.Nodes[id] = label;

        public void AddEdge(FakeMsaglGraph graph, string sourceId, string targetId, string? label) => graph.Edges.Add((sourceId, targetId));

        public bool IsDirected(FakeMsaglGraph graph) => graph.IsDirected;

        public IEnumerable<string> GetNodeIds(FakeMsaglGraph graph) => graph.Nodes.Keys;

        public IEnumerable<MsaglEdgeRecord> GetEdges(FakeMsaglGraph graph) =>
            graph.Edges.Select(edge => new MsaglEdgeRecord(edge.SourceId, edge.TargetId));
    }

    private sealed class WeightedEdge(int source, int target, double weight) : IEdge<int>
    {
        public int Source { get; } = source;

        public int Target { get; } = target;

        public double Weight { get; } = weight;
    }

    private sealed class CapacityEdge(int source, int target, double capacity) : IEdge<int>
    {
        public int Source { get; } = source;

        public int Target { get; } = target;

        public double Capacity { get; } = capacity;
    }

    private readonly record struct WeightedUndirectedEdge(int Source, int Target, double Weight) : IEdge<int>;

    [Fact]
    public void Quickstart_traversal_example_runs()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(1, 3),
            new Edge<int>(2, 4));

        var bfs = graph.Algorithms().Traversal().BreadthFirst(1);

        Assert.Equal([1, 2, 3, 4], bfs.VisitOrder);
    }

    [Fact]
    public void Quickstart_dijkstra_example_runs()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2),
            new(1, 3, 10)
        ]);

        var paths = graph.Algorithms().ShortestPath().Dijkstra(1, edge => edge.Weight);

        Assert.True(paths.TryGetPath(3, out var path));
        Assert.Equal([1, 2, 3], path);
    }

    [Fact]
    public void Quickstart_structure_example_runs()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3),
            new Edge<int>(4, 5));

        var components = graph.Algorithms().Structure().WeaklyConnectedComponents();

        Assert.Equal(2, components.ComponentCount);
    }

    [Fact]
    public void Quickstart_mst_example_runs()
    {
        var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2),
            new(1, 3, 5)
        ]);

        var mst = graph.KruskalMinimumSpanningForest(edge => edge.Weight);

        Assert.Equal(3d, mst.TotalWeight);
    }

    [Fact]
    public void Quickstart_graphml_example_runs()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3));

        var xml = GraphMlSerializer.WriteDirected(graph, value => value.ToString());
        var roundTripped = GraphMlSerializer.ReadDirected(xml, int.Parse);

        Assert.Equal(3, roundTripped.VertexCount);
        Assert.Equal(2, roundTripped.EdgeCount);
    }

    [Fact]
    public void Quickstart_dag_shortest_path_example_runs()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>(
        [
            new(1, 2, 2),
            new(1, 3, 5),
            new(2, 3, -1),
            new(3, 4, 2)
        ]);

        var result = graph.Algorithms().ShortestPath().DagShortestPaths(1, edge => edge.Weight);

        Assert.Equal(3d, result.DistanceTo(4));
    }

    [Fact]
    public void Quickstart_graphml_data_key_example_runs()
    {
        var start = new LabeledVertex("n1", "Start");
        var end = new LabeledVertex("n2", "End");

        var graph = Graph.CreateDirected<LabeledVertex, LabeledEdge>(
        [
            new(start, end, "road")
        ]);

        var xml = GraphMlSerializer.WriteDirected(
            graph,
            vertex => vertex.Id,
            new GraphMlWriteOptions<LabeledVertex, LabeledEdge>
            {
                DataKeys =
                [
                    new GraphMlDataKey("nodeLabel", GraphMlDataKeyTarget.Node, "label"),
                    new GraphMlDataKey("edgeKind", GraphMlDataKeyTarget.Edge, "kind")
                ],
                VertexDataSelector = vertex => new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["nodeLabel"] = vertex.Label
                },
                EdgeDataSelector = edge => new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["edgeKind"] = edge.Kind
                }
            });

        var read = GraphMlSerializer.ReadDirectedWithData<LabeledVertex, LabeledEdge>(
            xml,
            (id, data) => new LabeledVertex(id, data["nodeLabel"]),
            (source, target, data) => new LabeledEdge(source, target, data["edgeKind"]));

        Assert.Single(read.Graph.Edges);
        Assert.Contains(read.Graph.Vertices, vertex => vertex.Label == "Start");
    }

    [Fact]
    public void Quickstart_max_flow_example_runs()
    {
        var graph = Graph.CreateDirected<int, CapacityEdge>(
        [
            new(1, 2, 3),
            new(1, 3, 2),
            new(2, 4, 3),
            new(3, 4, 3)
        ]);

        var result = graph.Algorithms().Flow().EdmondsKarp(1, 4, edge => edge.Capacity);

        Assert.Equal(5d, result.MaxFlow);
    }

    [Fact]
    public void Quickstart_graphviz_example_runs()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3));

        var dot = DotSerializer.WriteDirected(
            graph,
            value => value.ToString(),
            new DotWriteOptions<int, Edge<int>>
            {
                GraphName = "Example",
                EdgeLabelSelector = edge => $"{edge.Source}->{edge.Target}"
            });

        Assert.Contains("digraph \"Example\" {", dot, StringComparison.Ordinal);
        Assert.Contains("\"1\" -> \"2\" [label=\"1->2\"];", dot, StringComparison.Ordinal);
    }

    [Fact]
    public void Quickstart_msagl_bridge_example_runs()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3));

        var adapter = new FakeMsaglAdapter();
        var native = MsaglBridge.ExportDirected(
            graph,
            value => value.ToString(),
            adapter);

        var imported = MsaglBridge.ImportDirected<FakeMsaglGraph, int, Edge<int>>(
            native,
            adapter,
            int.Parse,
            (source, target) => new Edge<int>(source, target));

        Assert.Equal(3, imported.VertexCount);
        Assert.Equal(2, imported.EdgeCount);
    }

    [Fact]
    public void Graph_theory_measurements_example_runs()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>(
        [
            new(1, 2, 2),
            new(1, 3, 6),
            new(2, 3, 2),
            new(2, 4, 2),
            new(3, 4, 2),
            new(4, 5, 1),
            new(5, 6, 1)
        ]);

        var measurements = graph.Algorithms().Measurements();
        var inDegrees = measurements.InDegrees();
        var outDegrees = measurements.OutDegrees();
        var eccentricity = measurements.Eccentricity(1, edge => edge.Weight);
        var distanceMetrics = measurements.DistanceMetrics(edge => edge.Weight);

        Assert.Equal(0, inDegrees[1]);
        Assert.Equal(2, outDegrees[1]);
        Assert.Equal(6d, eccentricity);
        Assert.Equal(double.PositiveInfinity, distanceMetrics.Diameter); // vertex 6 reaches nothing
        Assert.Equal(6d, distanceMetrics.Radius);
        Assert.Equal([1], distanceMetrics.Centers);
    }

    [Fact]
    public void Graph_theory_cut_vertices_bridges_and_matching_examples_run()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4),
            new(3, 5),
            new(5, 6)
        ]);

        var structure = graph.Algorithms().Structure();
        var cutVertices = structure.ArticulationPoints();
        var bridges = structure.Bridges();

        Assert.Equal([2, 3, 5], cutVertices);
        Assert.Equal(5, bridges.Count);

        var bipartite = Graph.CreateUndirected<string>(
        [
            new("U1", "V1"),
            new("U1", "V2"),
            new("U2", "V2"),
            new("U2", "V3"),
            new("U3", "V1"),
            new("U3", "V3")
        ]);

        var matching = bipartite.Algorithms().Matching().GreedyMaximal();

        Assert.Equal(3, matching.Size);
    }

    private readonly record struct RouteEdge(string Source, string Target, double Weight) : IEdge<string>;

    private static DirectedAdjacencyGraph<string, RouteEdge> RouteMap() => Graph.CreateDirected<string, RouteEdge>(
    [
        new("A", "B", 2),
        new("A", "C", 6),
        new("B", "C", 2),
        new("B", "D", 2),
        new("C", "D", 2),
        new("C", "E", 4),
        new("D", "E", 1),
        new("D", "F", 7),
        new("E", "F", 1)
    ]);

    [Fact]
    public void Shortest_paths_doc_route_example_matches()
    {
        var graph = RouteMap();

        var route = graph.ShortestPath("A", "F", edge => edge.Weight);

        Assert.NotNull(route);
        Assert.Equal("A -> B -> D -> E -> F (cost 6)", route.ToString());
        Assert.Equal(6d, route.Cost);
        Assert.Equal(4, route.Edges.Count);

        var fromWarehouse = graph.Dijkstra("A", edge => edge.Weight);
        Assert.Equal(5d, fromWarehouse.DistanceTo("E"));
        Assert.Equal("A -> B -> D (cost 4)", fromWarehouse.PathTo("D")!.ToString());
    }

    [Fact]
    public void Tuple_edges_build_graphs_without_ceremony()
    {
        var directed = Graph.CreateDirected<int>([(1, 2), (2, 3), (1, 3)]);
        var undirected = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);

        Assert.Equal(3, directed.EdgeCount);
        Assert.Equal([1, 3], directed.ShortestPath(1, 3)!);
        Assert.Equal(["a", "b", "c"], undirected.ShortestPath("a", "c")!);
    }

    [Fact]
    public void Implicit_search_doc_example_matches()
    {
        string[] maze =
        [
            "S.#.....",
            ".##.###.",
            "....#...",
            ".##...#E",
        ];

        var start = (X: 0, Y: 0);
        var exit = (X: 7, Y: 3);

        IEnumerable<(int X, int Y)> Moves((int X, int Y) p)
        {
            foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (-1, 0), (0, -1) })
            {
                var (x, y) = (p.X + dx, p.Y + dy);
                if (y >= 0 && y < maze.Length && x >= 0 && x < maze[y].Length && maze[y][x] != '#')
                {
                    yield return (x, y);
                }
            }
        }

        var result = Search.BreadthFirst(start, Moves, p => p == exit);

        Assert.True(result.Found);
        Assert.Equal(12, result.Cost);
        Assert.Equal(13, result.Path.Count);
        Assert.Equal((5, 3), result.Path[8]);
    }

    [Fact]
    public void Implicit_search_collection_expression_doc_example_matches()
    {
        var roads = new Dictionary<string, (string To, int Km)[]>
        {
            ["Ghent"] = [("Brussels", 56), ("Antwerp", 60)],
            ["Antwerp"] = [("Brussels", 45)],
        };

        var explicitTypes = Search.Dijkstra<string, int>(
            "Ghent",
            city => roads.TryGetValue(city, out var next) ? [.. next] : [],
            isTarget: city => city == "Brussels");

        var typedLambda = Search.Dijkstra(
            "Ghent",
            IEnumerable<(string, int)> (city) => roads.TryGetValue(city, out var next) ? [.. next] : [],
            isTarget: city => city == "Brussels");

        Assert.Equal(56, explicitTypes.Cost);
        Assert.Equal(["Ghent", "Brussels"], explicitTypes.Path);
        Assert.Equal(56, typedLambda.Cost);
    }

    [Fact]
    public void Quickstart_examples_match()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (1, 3), (2, 4)]);
        Assert.Equal([1, 2, 3, 4], graph.BreadthFirst(1));
        Assert.Equal([1, 2, 4], graph.ShortestPath(1, 4)!);

        (int, int)[] jumps = [(1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2)];
        var result = Search.BreadthFirst(
            (0, 0),
            square => jumps
                .Select(j => (square.Item1 + j.Item1, square.Item2 + j.Item2))
                .Where(s => s.Item1 is >= 0 and < 8 && s.Item2 is >= 0 and < 8),
            square => square == (7, 7));
        Assert.Equal(6, result.Cost);
    }

    private readonly record struct Cable(string Source, string Target, int Cost) : IEdge<string>;

    [Fact]
    public void Minimum_spanning_tree_doc_example_matches()
    {
        var network = Graph.CreateUndirected<string, Cable>(
        [
            new("hq", "branch-1", 4),
            new("hq", "branch-2", 7),
            new("branch-1", "branch-2", 2),
        ]);

        var plan = network.KruskalMinimumSpanningForest(cable => cable.Cost);

        Assert.Equal([new Cable("branch-1", "branch-2", 2), new Cable("hq", "branch-1", 4)], plan.Edges);
        Assert.Equal(6, plan.TotalWeight);
        Assert.Equal(plan.Edges.ToHashSet(), network.PrimMinimumSpanningForest(cable => cable.Cost).Edges.ToHashSet());
    }

    private sealed record Road(string Source, string Target, int Km) : IEdge<string>;

    [Fact]
    public void Readme_example_matches()
    {
        var roads = Graph.CreateDirected<string, Road>(
        [
            new("depot", "north", 4),
            new("depot", "east", 2),
            new("east", "north", 1),
            new("north", "harbour", 5),
        ]);

        var route = roads.ShortestPath("depot", "harbour", road => road.Km);

        Assert.Equal("depot -> east -> north -> harbour (cost 8)", route!.ToString());
    }
}
