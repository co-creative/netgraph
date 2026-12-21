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

    [Test]
    public async Task Add_edge_adds_vertices_and_is_visible_from_both_endpoints()
    {
        var graph = new UndirectedGraph<VertexId, Edge<VertexId>>();
        var edge = new Edge<VertexId>(new VertexId(1), new VertexId(2));

        graph.AddEdge(edge);

        await Assert.That(graph.VertexCount).IsEqualTo(2);
        await Assert.That(graph.EdgeCount).IsEqualTo(1);
        await Assert.That((await Assert.That(graph.AdjacentEdges(new VertexId(1))).HasSingleItem())).IsEqualTo(edge);
        await Assert.That((await Assert.That(graph.AdjacentEdges(new VertexId(2))).HasSingleItem())).IsEqualTo(edge);
    }

    [Test]
    public async Task Supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var graph = new UndirectedGraph<VertexNode, NodeClassEdge>();

        graph.AddEdge(new NodeClassEdge(a, b));

        await Assert.That(graph.VertexCount).IsEqualTo(2);
        await Assert.That(graph.EdgeCount).IsEqualTo(1);
        await Assert.That(graph.AdjacentEdges(a)).HasSingleItem();
        await Assert.That(graph.AdjacentEdges(b)).HasSingleItem();
    }

    [Test]
    public async Task Supports_record_struct_vertices_with_class_edge_type()
    {
        var graph = new UndirectedGraph<VertexId, StructVertexClassEdge>();

        graph.AddEdge(new StructVertexClassEdge(new VertexId(1), new VertexId(2)));

        await Assert.That(graph.VertexCount).IsEqualTo(2);
        await Assert.That(graph.EdgeCount).IsEqualTo(1);
    }

    [Test]
    public async Task Uses_custom_vertex_comparer()
    {
        var graph = new UndirectedGraph<string, Edge<string>>(StringComparer.OrdinalIgnoreCase);

        graph.AddEdge(new Edge<string>("A", "b"));
        graph.AddEdge(new Edge<string>("a", "C"));

        await Assert.That(graph.VertexCount).IsEqualTo(3);
        await Assert.That(graph.EdgeCount).IsEqualTo(2);
        await Assert.That(graph.AdjacentEdges("A").Count()).IsEqualTo(2);
    }

    [Test]
    public async Task Supports_collection_initializer()
    {
        var graph = new UndirectedGraph<int, Edge<int>>
        {
            new Edge<int>(1, 2),
            new Edge<int>(2, 3),
        };

        await Assert.That(graph.VertexCount).IsEqualTo(3);
        await Assert.That(graph.EdgeCount).IsEqualTo(2);
        await Assert.That(graph.Count()).IsEqualTo(2);
    }

    [Test]
    public async Task Self_loop_is_detected_with_the_graph_comparer()
    {
        var graph = new UndirectedGraph<string, Edge<string>>(StringComparer.OrdinalIgnoreCase);

        graph.AddEdge(new Edge<string>("a", "A"));

        await Assert.That(graph.VertexCount).IsEqualTo(1);
        await Assert.That(graph.AdjacentEdges("a")).HasSingleItem();
    }

    [Test]
    public async Task Exposes_the_vertex_comparer()
    {
        var graph = new UndirectedGraph<string, Edge<string>>(StringComparer.OrdinalIgnoreCase);

        await Assert.That(graph.VertexComparer).IsSameReferenceAs(StringComparer.OrdinalIgnoreCase);
    }
}
