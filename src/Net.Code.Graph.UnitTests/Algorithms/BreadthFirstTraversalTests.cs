using Net.Code.Graph.Algorithms.Traversal;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class BreadthFirstTraversalTests
{
    private readonly record struct VertexId(int Value);

    private sealed record VertexNode(string Id);

    private sealed class ClassEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Test]
    public async Task Breadth_first_returns_expected_order_for_record_struct_vertices()
    {
        var graph = Graph.CreateDirected<VertexId>();

        graph.AddEdge(new Edge<VertexId>(new VertexId(1), new VertexId(2)));
        graph.AddEdge(new Edge<VertexId>(new VertexId(1), new VertexId(3)));
        graph.AddEdge(new Edge<VertexId>(new VertexId(2), new VertexId(4)));
        graph.AddEdge(new Edge<VertexId>(new VertexId(3), new VertexId(5)));

        var result = graph.BreadthFirst(new VertexId(1));

        await Assert.That(result.VisitOrder).IsEquivalentTo([new VertexId(1), new VertexId(2), new VertexId(3), new VertexId(4), new VertexId(5)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Breadth_first_supports_class_vertices_and_class_edges()
    {
        var graph = Graph.CreateDirected<VertexNode, ClassEdge>();
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        graph.AddEdge(new ClassEdge(a, b));
        graph.AddEdge(new ClassEdge(a, c));

        var result = graph.BreadthFirst(a);

        await Assert.That(result.VisitOrder).IsEquivalentTo([a, b, c], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Breadth_first_throws_when_start_vertex_is_missing()
    {
        var graph = Graph.CreateDirected<VertexId>();

        var exception = Assert.ThrowsExactly<ArgumentException>(() => graph.BreadthFirst(new VertexId(10)));

        await Assert.That(exception.ParamName).IsEqualTo("start");
    }
}
