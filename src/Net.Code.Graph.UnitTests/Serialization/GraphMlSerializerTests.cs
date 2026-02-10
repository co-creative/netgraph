using System.Globalization;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class GraphMlSerializerTests
{
    private sealed record VertexNode(string Id);

    private sealed class NodeEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Fact]
    public void Directed_graph_round_trips_with_record_struct_vertices()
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

        Assert.Equal(3, roundTripped.VertexCount);
        Assert.Equal(2, roundTripped.EdgeCount);
        Assert.Contains(new Edge<int>(1, 2), roundTripped.Edges);
        Assert.Contains(new Edge<int>(2, 3), roundTripped.Edges);
    }

    [Fact]
    public void Undirected_graph_round_trips_with_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>();
        graph.AddEdge(new NodeEdge(a, b));
        graph.AddEdge(new NodeEdge(b, c));

        var graphMl = GraphMlSerializer.WriteUndirected(graph, node => node.Id);
        var roundTripped = GraphMlSerializer.ReadUndirected(graphMl, id => new VertexNode(id));

        Assert.Equal(3, roundTripped.VertexCount);
        Assert.Equal(2, roundTripped.EdgeCount);
        Assert.Contains(new VertexNode("A"), roundTripped.Vertices);
        Assert.Contains(new VertexNode("B"), roundTripped.Vertices);
        Assert.Contains(new VertexNode("C"), roundTripped.Vertices);
    }

    [Fact]
    public void Read_directed_throws_for_malformed_graphml()
    {
        var malformed = "<graphml><graph edgedefault=\"directed\"></graph>";

        Assert.Throws<FormatException>(() => GraphMlSerializer.ReadDirected(malformed, int.Parse));
    }

    [Fact]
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

        Assert.Throws<FormatException>(() => GraphMlSerializer.ReadDirected(graphMl, value => value));
    }

    [Fact]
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

        Assert.Throws<NotSupportedException>(() => GraphMlSerializer.ReadDirected(withHyperedge, value => value));
    }

    [Fact]
    public void Read_directed_rejects_undirected_edge_default()
    {
        const string undirectedGraph = """
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph edgedefault="undirected">
                <node id="n1" />
              </graph>
            </graphml>
            """;

        Assert.Throws<NotSupportedException>(() => GraphMlSerializer.ReadDirected(undirectedGraph, value => value));
    }

    [Fact]
    public void Read_undirected_rejects_directed_edge_default()
    {
        const string directedGraph = """
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <graph edgedefault="directed">
                <node id="n1" />
              </graph>
            </graphml>
            """;

        Assert.Throws<NotSupportedException>(() => GraphMlSerializer.ReadUndirected(directedGraph, value => value));
    }
}
