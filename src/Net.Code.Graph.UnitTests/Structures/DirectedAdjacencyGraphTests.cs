using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Structures;

public sealed class DirectedAdjacencyGraphTests
{
    private readonly record struct VertexId(int Value);

    private sealed record VertexNode(string Id);

    private sealed class ClassEdge(VertexId source, VertexId target) : IEdge<VertexId>
    {
        public VertexId Source { get; } = source;

        public VertexId Target { get; } = target;
    }

    [Fact]
    public void Add_edge_auto_adds_missing_vertices_for_record_struct_vertices()
    {
        var graph = new DirectedAdjacencyGraph<VertexId, Edge<VertexId>>();
        var edge = new Edge<VertexId>(new VertexId(1), new VertexId(2));

        graph.AddEdge(edge);

        Assert.Equal(2, graph.VertexCount);
        Assert.Equal(1, graph.EdgeCount);
        Assert.Contains(new VertexId(1), graph.Vertices);
        Assert.Contains(new VertexId(2), graph.Vertices);
        Assert.Equal(edge, Assert.Single(graph.OutEdges(new VertexId(1))));
    }

    [Fact]
    public void Supports_class_vertex_type_with_default_edge_struct()
    {
        var graph = Graph.CreateDirected<VertexNode>();
        var source = new VertexNode("A");
        var target = new VertexNode("B");

        graph.AddEdge(new Edge<VertexNode>(source, target));

        Assert.Equal(2, graph.VertexCount);
        Assert.Single(graph.OutEdges(source));
        Assert.Empty(graph.OutEdges(target));
    }

    [Fact]
    public void Supports_class_edge_type_with_record_struct_vertices()
    {
        var graph = Graph.CreateDirected<VertexId, ClassEdge>();

        graph.AddEdge(new ClassEdge(new VertexId(1), new VertexId(2)));

        Assert.Equal(2, graph.VertexCount);
        Assert.Equal(1, graph.EdgeCount);
        Assert.Single(graph.OutEdges(new VertexId(1)));
    }
}
