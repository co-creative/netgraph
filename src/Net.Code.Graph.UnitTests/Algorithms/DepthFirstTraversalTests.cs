using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Traversal;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class DepthFirstTraversalTests
{
    private readonly record struct VertexId(int Value);

    private sealed record VertexNode(string Id);

    private sealed class NodeClassEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Fact]
    public void Depth_first_returns_expected_order_for_record_struct_vertices()
    {
        var graph = Graph.CreateDirected<VertexId>();

        graph.AddEdge(new Edge<VertexId>(new VertexId(1), new VertexId(2)));
        graph.AddEdge(new Edge<VertexId>(new VertexId(1), new VertexId(3)));
        graph.AddEdge(new Edge<VertexId>(new VertexId(2), new VertexId(4)));
        graph.AddEdge(new Edge<VertexId>(new VertexId(3), new VertexId(5)));

        var result = graph.DepthFirst(new VertexId(1));

        Assert.Equal(
            [new VertexId(1), new VertexId(2), new VertexId(4), new VertexId(3), new VertexId(5)],
            result.VisitOrder);
    }

    [Fact]
    public void Depth_first_supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateDirected<VertexNode, NodeClassEdge>();
        graph.AddEdge(new NodeClassEdge(a, b));
        graph.AddEdge(new NodeClassEdge(b, c));

        var result = graph.DepthFirst(a);

        Assert.Equal([a, b, c], result.VisitOrder);
    }

    [Fact]
    public void Depth_first_handles_cycles_without_revisiting_vertices()
    {
        var graph = Graph.CreateDirected<int>();
        graph.AddEdge(new Edge<int>(1, 2));
        graph.AddEdge(new Edge<int>(2, 3));
        graph.AddEdge(new Edge<int>(3, 1));

        var result = graph.DepthFirst(1);

        Assert.Equal([1, 2, 3], result.VisitOrder);
    }

    [Fact]
    public void Depth_first_throws_when_start_vertex_is_missing()
    {
        var graph = Graph.CreateDirected<int>();

        var exception = Assert.Throws<ArgumentException>(() => graph.DepthFirst(10));

        Assert.Equal("startVertex", exception.ParamName);
    }

    [Fact]
    public void Traversal_algorithms_follow_insertion_order_for_deterministic_results()
    {
        var graph = Graph.CreateDirected<int>();
        graph.AddEdge(new Edge<int>(1, 3));
        graph.AddEdge(new Edge<int>(1, 2));
        graph.AddEdge(new Edge<int>(1, 4));

        var breadthFirst = graph.BreadthFirst(1, new TraversalOptions<int>());
        var depthFirst = graph.DepthFirst(1, new TraversalOptions<int>());

        Assert.Equal([1, 3, 2, 4], breadthFirst.VisitOrder);
        Assert.Equal([1, 3, 2, 4], depthFirst.VisitOrder);
    }
}
