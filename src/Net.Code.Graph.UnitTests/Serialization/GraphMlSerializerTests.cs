using System.Globalization;
using System.Xml.Linq;
using Net.Code.Graph.Serialization.GraphMl;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class GraphMlSerializerTests
{
    private readonly record struct DataVertex(string Id, string Label);

    private sealed class DataEdge(DataVertex source, DataVertex target, string kind) : IEdge<DataVertex>
    {
        public DataVertex Source { get; } = source;

        public DataVertex Target { get; } = target;

        public string Kind { get; } = kind;
    }

    private sealed record VertexNode(string Id);

    private sealed class NodeEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Test]
    public async Task Directed_graph_round_trips_with_record_struct_vertices()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3));

        var graphMl = GraphMlSerializer.WriteDirected(
            graph,
            value => value.ToString(CultureInfo.InvariantCulture));

        var roundTripped = GraphMlSerializer.ReadDirected(
            graphMl,
            value => int.Parse(value, CultureInfo.InvariantCulture));

        await Assert.That(roundTripped.VertexCount).IsEqualTo(3);
        await Assert.That(roundTripped.EdgeCount).IsEqualTo(2);
        await Assert.That(roundTripped.Edges).Contains(new Edge<int>(1, 2));
        await Assert.That(roundTripped.Edges).Contains(new Edge<int>(2, 3));
    }

    [Test]
    public async Task Undirected_graph_round_trips_with_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>();
        graph.AddEdge(new NodeEdge(a, b));
        graph.AddEdge(new NodeEdge(b, c));

        var graphMl = GraphMlSerializer.WriteUndirected(graph, node => node.Id);
        var roundTripped = GraphMlSerializer.ReadUndirected(graphMl, id => new VertexNode(id));

        await Assert.That(roundTripped.VertexCount).IsEqualTo(3);
        await Assert.That(roundTripped.EdgeCount).IsEqualTo(2);
        await Assert.That(roundTripped.Vertices).Contains(new VertexNode("A"));
        await Assert.That(roundTripped.Vertices).Contains(new VertexNode("B"));
        await Assert.That(roundTripped.Vertices).Contains(new VertexNode("C"));
    }

    [Test]
    public void Read_directed_throws_for_malformed_graphml()
    {
        var malformed = "<graphml><graph edgedefault=\"directed\"></graph>";

        Assert.ThrowsExactly<FormatException>(() => GraphMlSerializer.ReadDirected(malformed, int.Parse));
    }

    [Test]
    public void Read_directed_throws_when_edge_references_unknown_vertex()
    {
        const string graphMl = """
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph edgedefault="directed">
                <node id="n1" />
                <edge source="n1" target="n2" />
              </graph>
            </graphml>
            """;

        Assert.ThrowsExactly<FormatException>(() => GraphMlSerializer.ReadDirected(graphMl, value => value));
    }

    [Test]
    public void Read_throws_for_unsupported_graphml_features()
    {
        const string withHyperedge = """
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph edgedefault="directed">
                <node id="n1" />
                <hyperedge id="h1" />
              </graph>
            </graphml>
            """;

        Assert.ThrowsExactly<NotSupportedException>(() => GraphMlSerializer.ReadDirected(withHyperedge, value => value));
    }

    [Test]
    public void Read_directed_rejects_undirected_edge_default()
    {
        const string undirectedGraph = """
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph edgedefault="undirected">
                <node id="n1" />
              </graph>
            </graphml>
            """;

        Assert.ThrowsExactly<NotSupportedException>(() => GraphMlSerializer.ReadDirected(undirectedGraph, value => value));
    }

    [Test]
    public void Read_undirected_rejects_directed_edge_default()
    {
        const string directedGraph = """
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph edgedefault="directed">
                <node id="n1" />
              </graph>
            </graphml>
            """;

        Assert.ThrowsExactly<NotSupportedException>(() => GraphMlSerializer.ReadUndirected(directedGraph, value => value));
    }

    [Test]
    public async Task Write_directed_emits_graphml_data_keys_and_data_elements()
    {
        var a = new DataVertex("n1", "Alpha");
        var b = new DataVertex("n2", "Beta");

        var graph = Graph.CreateDirected<DataVertex, DataEdge>();
        graph.AddEdge(new DataEdge(a, b, "road"));

        var options = new GraphMlWriteOptions<DataVertex, DataEdge>
        {
            DataKeys =
            [
                new GraphMlDataKey("nodeLabel", GraphMlDataKeyTarget.Node, "label"),
                new GraphMlDataKey("edgeKind", GraphMlDataKeyTarget.Edge, "kind"),
                new GraphMlDataKey("graphTitle", GraphMlDataKeyTarget.Graph, "title")
            ],
            GraphData = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["graphTitle"] = "Demo Graph"
            },
            VertexDataSelector = vertex => new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["nodeLabel"] = vertex.Label
            },
            EdgeDataSelector = edge => new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["edgeKind"] = edge.Kind
            }
        };

        var graphMl = GraphMlSerializer.WriteDirected(graph, vertex => vertex.Id, options);
        var document = XDocument.Parse(graphMl);
        XNamespace graphMlNamespace = "http://graphml.graphdrawing.org/xmlns";

        await Assert.That(document.Root!.Elements(graphMlNamespace + "key").Count()).IsEqualTo(3);

        var graphElement = document.Root.Element(graphMlNamespace + "graph");
        await Assert.That(graphElement).IsNotNull();
        await Assert.That(graphElement!.Elements(graphMlNamespace + "data").Single().Value).IsEqualTo("Demo Graph");

        var firstNodeData = graphElement.Elements(graphMlNamespace + "node")
            .First()
            .Elements(graphMlNamespace + "data")
            .Single()
            .Value;
        await Assert.That(firstNodeData).IsEqualTo("Alpha");

        var edgeData = graphElement.Elements(graphMlNamespace + "edge")
            .Single()
            .Elements(graphMlNamespace + "data")
            .Single()
            .Value;
        await Assert.That(edgeData).IsEqualTo("road");
    }

    [Test]
    public async Task Read_directed_with_data_round_trips_vertex_edge_and_graph_data()
    {
        var a = new DataVertex("n1", "Alpha");
        var b = new DataVertex("n2", "Beta");

        var graph = Graph.CreateDirected<DataVertex, DataEdge>();
        graph.AddEdge(new DataEdge(a, b, "road"));

        var options = new GraphMlWriteOptions<DataVertex, DataEdge>
        {
            DataKeys =
            [
                new GraphMlDataKey("nodeLabel", GraphMlDataKeyTarget.Node, "label"),
                new GraphMlDataKey("edgeKind", GraphMlDataKeyTarget.Edge, "kind"),
                new GraphMlDataKey("graphTitle", GraphMlDataKeyTarget.Graph, "title")
            ],
            GraphData = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["graphTitle"] = "Demo Graph"
            },
            VertexDataSelector = vertex => new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["nodeLabel"] = vertex.Label
            },
            EdgeDataSelector = edge => new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["edgeKind"] = edge.Kind
            }
        };

        var graphMl = GraphMlSerializer.WriteDirected(graph, vertex => vertex.Id, options);

        var readResult = GraphMlSerializer.ReadDirectedWithData<DataVertex, DataEdge>(
            graphMl,
            (id, data) => new DataVertex(id, data["nodeLabel"]),
            (source, target, data) => new DataEdge(source, target, data["edgeKind"]));

        await Assert.That(readResult.GraphData["graphTitle"]).IsEqualTo("Demo Graph");
        await Assert.That(readResult.DataKeys.Count).IsEqualTo(3);

        var roundTripped = readResult.Graph;
        await Assert.That(roundTripped.VertexCount).IsEqualTo(2);
        await Assert.That(roundTripped.EdgeCount).IsEqualTo(1);

        await Assert.That(roundTripped.Vertices).Contains(vertex => vertex.Id == "n1" && vertex.Label == "Alpha");
        await Assert.That(roundTripped.Vertices).Contains(vertex => vertex.Id == "n2" && vertex.Label == "Beta");
        await Assert.That(roundTripped.Edges).Contains(edge => edge.Kind == "road");
    }

    [Test]
    public void Write_directed_with_data_throws_when_data_key_is_not_declared()
    {
        var graph = Graph.FromEdges(new Edge<int>(1, 2));

        var options = new GraphMlWriteOptions<int, Edge<int>>
        {
            VertexDataSelector = _ => new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["missing"] = "value"
            }
        };

        Assert.ThrowsExactly<ArgumentException>(() => GraphMlSerializer.WriteDirected(graph, value => value.ToString(CultureInfo.InvariantCulture), options));
    }

    [Test]
    public void Read_directed_with_data_throws_for_unknown_data_key_reference()
    {
        const string graphMl = """
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph edgedefault="directed">
                <node id="n1">
                  <data key="missing">v</data>
                </node>
              </graph>
            </graphml>
            """;

        Assert.ThrowsExactly<FormatException>(() => GraphMlSerializer.ReadDirectedWithData(
            graphMl,
            (id, _) => id,
            (source, target, _) => new Edge<string>(source, target)));
    }

    [Test]
    public void Read_directed_rejects_unsupported_key_target()
    {
        const string graphMl = """
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <key id="k1" for="hyperedge" attr.name="x" attr.type="string" />
              <graph edgedefault="directed">
                <node id="n1" />
              </graph>
            </graphml>
            """;

        Assert.ThrowsExactly<NotSupportedException>(() => GraphMlSerializer.ReadDirected(graphMl, value => value));
    }
}
