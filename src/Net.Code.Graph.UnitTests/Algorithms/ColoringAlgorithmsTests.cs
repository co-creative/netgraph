using Net.Code.Graph.Algorithms.Coloring;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class ColoringAlgorithmsTests
{
    private readonly record struct VertexId(int Value);

    private readonly record struct StructEdge(VertexId Source, VertexId Target) : IEdge<VertexId>;

    private sealed record VertexNode(string Id);

    private sealed class NodeEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Test]
    public async Task Greedy_coloring_returns_deterministic_coloring_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);
        var v5 = new VertexId(5);

        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(v1, v2),
            new(v2, v3),
            new(v3, v4),
            new(v4, v5),
            new(v5, v1)
        ]);

        var coloring = graph.GreedyColoring();

        await Assert.That(coloring.ColorCount).IsEqualTo(3);
        await Assert.That(coloring.GetColor(v1)).IsEqualTo(0);
        await Assert.That(coloring.GetColor(v2)).IsEqualTo(1);
        await Assert.That(coloring.GetColor(v3)).IsEqualTo(0);
        await Assert.That(coloring.GetColor(v4)).IsEqualTo(1);
        await Assert.That(coloring.GetColor(v5)).IsEqualTo(2);
    }

    [Test]
    public async Task Greedy_coloring_supports_class_vertices_and_edges_through_facade()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(a, b),
            new(b, c),
            new(c, d),
            new(d, a)
        ]);

        var coloring = graph.Algorithms().Coloring().Greedy();

        await Assert.That(coloring.ColorCount).IsEqualTo(2);
        await Assert.That(coloring.GetColor(c)).IsEqualTo(coloring.GetColor(a));
        await Assert.That(coloring.GetColor(d)).IsEqualTo(coloring.GetColor(b));
        await Assert.That(coloring.GetColor(b)).IsNotEqualTo(coloring.GetColor(a));
    }

    [Test]
    public void Greedy_coloring_throws_for_self_loop()
    {
        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(new VertexId(1), new VertexId(1))
        ]);

        Assert.ThrowsExactly<InvalidOperationException>(() => graph.GreedyColoring());
    }
}
