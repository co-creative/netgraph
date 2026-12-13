using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Structures;

public sealed class UndirectedGraphTests
{
    private readonly record struct VertexId(int Value);

    private sealed record VertexNode(string Id);

    private sealed class StructVertexClassEdge(VertexId source, VertexId target) : IEdge<VertexId>
    {
        public VertexId Source { get; } = source;

        public VertexId Target { get; } = target;
    }

    private sealed class NodeClassEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Fact]
    public void Add_edge_adds_vertices_and_is_visible_from_both_endpoints()
    {
        var graph = new UndirectedGraph<VertexId, Edge<VertexId>>();
        var edge = new Edge<VertexId>(new VertexId(1), new VertexId(2));

        graph.AddEdge(edge);

        Assert.Equal(2, graph.VertexCount);
        Assert.Equal(1, graph.EdgeCount);
        Assert.Equal(edge, Assert.Single(graph.AdjacentEdges(new VertexId(1))));
        Assert.Equal(edge, Assert.Single(graph.AdjacentEdges(new VertexId(2))));
    }

    [Fact]
    public void Supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var graph = new UndirectedGraph<VertexNode, NodeClassEdge>();

        graph.AddEdge(new NodeClassEdge(a, b));

        Assert.Equal(2, graph.VertexCount);
        Assert.Equal(1, graph.EdgeCount);
        Assert.Single(graph.AdjacentEdges(a));
        Assert.Single(graph.AdjacentEdges(b));
    }

    [Fact]
    public void Supports_record_struct_vertices_with_class_edge_type()
    {
        var graph = new UndirectedGraph<VertexId, StructVertexClassEdge>();

        graph.AddEdge(new StructVertexClassEdge(new VertexId(1), new VertexId(2)));

        Assert.Equal(2, graph.VertexCount);
        Assert.Equal(1, graph.EdgeCount);
    }

    [Fact]
    public void Uses_custom_vertex_comparer()
    {
        var graph = new UndirectedGraph<string, Edge<string>>(StringComparer.OrdinalIgnoreCase);

        graph.AddEdge(new Edge<string>("A", "b"));
        graph.AddEdge(new Edge<string>("a", "C"));

        Assert.Equal(3, graph.VertexCount);
        Assert.Equal(2, graph.EdgeCount);
        Assert.Equal(2, graph.AdjacentEdges("A").Count());
    }

    [Fact]
    public void Supports_collection_initializer()
    {
        var graph = new UndirectedGraph<int, Edge<int>>
        {
            new Edge<int>(1, 2),
            new Edge<int>(2, 3),
        };

        Assert.Equal(3, graph.VertexCount);
        Assert.Equal(2, graph.EdgeCount);
        Assert.Equal(2, graph.Count());
    }

    [Fact]
    public void Self_loop_is_detected_with_the_graph_comparer()
    {
        var graph = new UndirectedGraph<string, Edge<string>>(StringComparer.OrdinalIgnoreCase);

        graph.AddEdge(new Edge<string>("a", "A"));

        Assert.Equal(1, graph.VertexCount);
        Assert.Single(graph.AdjacentEdges("a"));
    }

    [Fact]
    public void Exposes_the_vertex_comparer()
    {
        var graph = new UndirectedGraph<string, Edge<string>>(StringComparer.OrdinalIgnoreCase);

        Assert.Same(StringComparer.OrdinalIgnoreCase, graph.VertexComparer);
    }
}
