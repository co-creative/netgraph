using System.Globalization;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Msagl;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class MsaglBridgeTests
{
    private sealed class WeightedClassEdge(int source, int target, double weight) : IEdge<int>
    {
        public int Source { get; } = source;

        public int Target { get; } = target;

        public double Weight { get; } = weight;
    }

    private sealed class ClassVertex(string id)
    {
        public string Id { get; } = id;
    }

    private readonly record struct StructEdge(ClassVertex Source, ClassVertex Target, int Weight) : IEdge<ClassVertex>;

    private sealed class FakeMsaglGraph
    {
        public bool IsDirected { get; set; }

        public Dictionary<string, string?> Nodes { get; } = new(StringComparer.Ordinal);

        public List<FakeMsaglEdge> Edges { get; } = [];
    }

    private readonly record struct FakeMsaglEdge(string SourceId, string TargetId, string? Label);

    private sealed class FakeMsaglAdapter :
        IMsaglExportAdapter<FakeMsaglGraph>,
        IMsaglImportAdapter<FakeMsaglGraph>
    {
        public FakeMsaglGraph CreateGraph(bool directed) => new() { IsDirected = directed };

        public void AddNode(FakeMsaglGraph graph, string id, string? label)
        {
            graph.Nodes[id] = label;
        }

        public void AddEdge(FakeMsaglGraph graph, string sourceId, string targetId, string? label)
        {
            graph.Edges.Add(new FakeMsaglEdge(sourceId, targetId, label));
        }

        public bool IsDirected(FakeMsaglGraph graph) => graph.IsDirected;

        public IEnumerable<string> GetNodeIds(FakeMsaglGraph graph) => graph.Nodes.Keys;

        public IEnumerable<MsaglEdgeRecord> GetEdges(FakeMsaglGraph graph) =>
            graph.Edges.Select(edge => new MsaglEdgeRecord(edge.SourceId, edge.TargetId, edge.Label));
    }

    [Fact]
    public void Export_directed_maps_graph_into_adapter()
    {
        var graph = Graph.CreateDirected<int, WeightedClassEdge>();
        graph.AddEdge(new WeightedClassEdge(1, 2, 1.5));
        graph.AddEdge(new WeightedClassEdge(2, 3, 2.5));

        var adapter = new FakeMsaglAdapter();
        var exported = MsaglBridge.ExportDirected(
            graph,
            value => value.ToString(CultureInfo.InvariantCulture),
            adapter,
            new MsaglExportOptions<int, WeightedClassEdge>
            {
                VertexLabelSelector = value => $"V{value}",
                EdgeLabelSelector = edge => edge.Weight.ToString(CultureInfo.InvariantCulture)
            });

        Assert.True(exported.IsDirected);
        Assert.Equal(3, exported.Nodes.Count);
        Assert.Equal("V1", exported.Nodes["1"]);
        Assert.Equal(2, exported.Edges.Count);
        Assert.Contains(exported.Edges, edge => edge.SourceId == "1" && edge.TargetId == "2" && edge.Label == "1.5");
        Assert.Contains(exported.Edges, edge => edge.SourceId == "2" && edge.TargetId == "3" && edge.Label == "2.5");
    }

    [Fact]
    public void Export_undirected_supports_class_vertices_and_struct_edges()
    {
        var a = new ClassVertex("A");
        var b = new ClassVertex("B");

        var graph = Graph.CreateUndirected<ClassVertex, StructEdge>();
        graph.AddEdge(new StructEdge(a, b, 7));

        var adapter = new FakeMsaglAdapter();
        var exported = MsaglBridge.ExportUndirected(
            graph,
            vertex => vertex.Id,
            adapter,
            new MsaglExportOptions<ClassVertex, StructEdge>
            {
                EdgeLabelSelector = edge => edge.Weight.ToString(CultureInfo.InvariantCulture)
            });

        Assert.False(exported.IsDirected);
        Assert.Equal(2, exported.Nodes.Count);
        Assert.Single(exported.Edges);
        Assert.Equal("7", exported.Edges[0].Label);
    }

    [Fact]
    public void Directed_round_trip_via_msagl_boundary_preserves_structure()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3),
            new Edge<int>(1, 3));

        var adapter = new FakeMsaglAdapter();
        var exported = MsaglBridge.ExportDirected(
            graph,
            value => value.ToString(CultureInfo.InvariantCulture),
            adapter);

        var imported = MsaglBridge.ImportDirected<FakeMsaglGraph, int, Edge<int>>(
            exported,
            adapter,
            value => int.Parse(value, CultureInfo.InvariantCulture),
            (source, target) => new Edge<int>(source, target));

        Assert.Equal(3, imported.VertexCount);
        Assert.Equal(3, imported.EdgeCount);
        Assert.Contains(new Edge<int>(1, 2), imported.Edges);
        Assert.Contains(new Edge<int>(2, 3), imported.Edges);
        Assert.Contains(new Edge<int>(1, 3), imported.Edges);
    }

    [Fact]
    public void Import_directed_throws_when_adapter_reports_undirected_graph()
    {
        var graph = new FakeMsaglGraph { IsDirected = false };
        graph.Nodes["n1"] = "N1";

        var adapter = new FakeMsaglAdapter();

        Assert.Throws<NotSupportedException>(() => MsaglBridge.ImportDirected<FakeMsaglGraph, string, Edge<string>>(
            graph,
            adapter,
            value => value,
            (source, target) => new Edge<string>(source, target)));
    }

    [Fact]
    public void Import_directed_throws_when_edge_references_unknown_node()
    {
        var graph = new FakeMsaglGraph { IsDirected = true };
        graph.Nodes["n1"] = "N1";
        graph.Edges.Add(new FakeMsaglEdge("n1", "n2", null));

        var adapter = new FakeMsaglAdapter();

        Assert.Throws<FormatException>(() => MsaglBridge.ImportDirected<FakeMsaglGraph, string, Edge<string>>(
            graph,
            adapter,
            value => value,
            (source, target) => new Edge<string>(source, target)));
    }
}
