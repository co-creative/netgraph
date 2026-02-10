using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Graphviz;
using Net.Code.Graph.Msagl;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Structures;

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

        Assert.Equal(3d, result.GetDistance(4));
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

        var result = graph.Algorithms().Flow().EdmondsKarpMaxFlow(1, 4, edge => edge.Capacity);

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
        Assert.Equal(6d, distanceMetrics.Diameter);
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

        var matching = bipartite.Algorithms().Matching().GreedyMaximalMatching();

        Assert.Equal(3, matching.Size);
    }
}
