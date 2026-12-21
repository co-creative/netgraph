using Net.Code.Graph.Algorithms.SpanningTrees;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class MinimumSpanningTreeTests
{
    private readonly record struct VertexId(int Value);

    private readonly record struct WeightedStructEdge(VertexId Source, VertexId Target, double Weight) : IEdge<VertexId>;

    private sealed record VertexNode(string Id);

    private sealed class WeightedNodeEdge(VertexNode source, VertexNode target, double weight) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;

        public double Weight { get; } = weight;
    }

    [Test]
    public async Task Kruskal_returns_expected_tree_for_record_struct_vertices_and_edges()
    {
        var graph = Graph.CreateUndirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, 2));
        graph.AddEdge(new WeightedStructEdge(v1, v3, 3));
        graph.AddEdge(new WeightedStructEdge(v3, v4, 4));
        graph.AddEdge(new WeightedStructEdge(v2, v4, 5));

        var result = graph.KruskalMinimumSpanningForest(edge => edge.Weight);

        await Assert.That(result.IsSpanningTree).IsTrue();
        await Assert.That(result.ComponentCount).IsEqualTo(1);
        await Assert.That(result.Edges.Count).IsEqualTo(3);
        await Assert.That(result.TotalWeight).IsEqualTo(7d);
    }

    [Test]
    public async Task Prim_returns_expected_tree_for_record_struct_vertices_and_edges()
    {
        var graph = Graph.CreateUndirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, 2));
        graph.AddEdge(new WeightedStructEdge(v1, v3, 3));
        graph.AddEdge(new WeightedStructEdge(v3, v4, 4));
        graph.AddEdge(new WeightedStructEdge(v2, v4, 5));

        var result = graph.PrimMinimumSpanningForest(edge => edge.Weight);

        await Assert.That(result.IsSpanningTree).IsTrue();
        await Assert.That(result.ComponentCount).IsEqualTo(1);
        await Assert.That(result.Edges.Count).IsEqualTo(3);
        await Assert.That(result.TotalWeight).IsEqualTo(7d);
    }

    [Test]
    public async Task Kruskal_supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var graph = Graph.CreateUndirected<VertexNode, WeightedNodeEdge>();
        graph.AddEdge(new WeightedNodeEdge(a, b, 4));
        graph.AddEdge(new WeightedNodeEdge(a, c, 1));
        graph.AddEdge(new WeightedNodeEdge(c, b, 2));
        graph.AddEdge(new WeightedNodeEdge(b, d, 3));
        graph.AddEdge(new WeightedNodeEdge(c, d, 5));

        var result = graph.KruskalMinimumSpanningForest(edge => edge.Weight);

        await Assert.That(result.IsSpanningTree).IsTrue();
        await Assert.That(result.ComponentCount).IsEqualTo(1);
        await Assert.That(result.Edges.Count).IsEqualTo(3);
        await Assert.That(result.TotalWeight).IsEqualTo(6d);
    }

    [Test]
    public async Task Prim_supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var graph = Graph.CreateUndirected<VertexNode, WeightedNodeEdge>();
        graph.AddEdge(new WeightedNodeEdge(a, b, 4));
        graph.AddEdge(new WeightedNodeEdge(a, c, 1));
        graph.AddEdge(new WeightedNodeEdge(c, b, 2));
        graph.AddEdge(new WeightedNodeEdge(b, d, 3));
        graph.AddEdge(new WeightedNodeEdge(c, d, 5));

        var result = graph.PrimMinimumSpanningForest(edge => edge.Weight);

        await Assert.That(result.IsSpanningTree).IsTrue();
        await Assert.That(result.ComponentCount).IsEqualTo(1);
        await Assert.That(result.Edges.Count).IsEqualTo(3);
        await Assert.That(result.TotalWeight).IsEqualTo(6d);
    }

    [Test]
    public async Task Kruskal_returns_minimum_spanning_forest_for_disconnected_graphs()
    {
        var graph = Graph.CreateUndirected<VertexId, WeightedStructEdge>();
        graph.AddEdge(new WeightedStructEdge(new VertexId(1), new VertexId(2), 1));
        graph.AddEdge(new WeightedStructEdge(new VertexId(3), new VertexId(4), 2));
        graph.AddVertex(new VertexId(5));

        var result = graph.KruskalMinimumSpanningForest(edge => edge.Weight);

        await Assert.That(result.IsSpanningTree).IsFalse();
        await Assert.That(result.ComponentCount).IsEqualTo(3);
        await Assert.That(result.Edges.Count).IsEqualTo(2);
        await Assert.That(result.TotalWeight).IsEqualTo(3d);
    }

    [Test]
    public async Task Prim_returns_minimum_spanning_forest_for_disconnected_graphs()
    {
        var graph = Graph.CreateUndirected<VertexId, WeightedStructEdge>();
        graph.AddEdge(new WeightedStructEdge(new VertexId(1), new VertexId(2), 1));
        graph.AddEdge(new WeightedStructEdge(new VertexId(3), new VertexId(4), 2));
        graph.AddVertex(new VertexId(5));

        var result = graph.PrimMinimumSpanningForest(edge => edge.Weight);

        await Assert.That(result.IsSpanningTree).IsFalse();
        await Assert.That(result.ComponentCount).IsEqualTo(3);
        await Assert.That(result.Edges.Count).IsEqualTo(2);
        await Assert.That(result.TotalWeight).IsEqualTo(3d);
    }

    [Test]
    public async Task Kruskal_uses_insertion_order_for_equal_weight_ties()
    {
        var graph = Graph.CreateUndirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        var e1 = new WeightedStructEdge(v1, v2, 1);
        var e2 = new WeightedStructEdge(v1, v3, 1);
        var e3 = new WeightedStructEdge(v2, v4, 1);
        var e4 = new WeightedStructEdge(v3, v4, 1);

        graph.AddEdge(e1);
        graph.AddEdge(e2);
        graph.AddEdge(e3);
        graph.AddEdge(e4);

        var result = graph.KruskalMinimumSpanningForest(edge => edge.Weight);

        await Assert.That(result.Edges).IsEquivalentTo([e1, e2, e3], CollectionOrdering.Matching);
        await Assert.That(result.TotalWeight).IsEqualTo(3d);
    }

    [Test]
    public async Task Prim_uses_insertion_order_for_equal_weight_ties()
    {
        var graph = Graph.CreateUndirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        var e1 = new WeightedStructEdge(v1, v2, 1);
        var e2 = new WeightedStructEdge(v1, v3, 1);
        var e3 = new WeightedStructEdge(v2, v4, 1);
        var e4 = new WeightedStructEdge(v3, v4, 1);

        graph.AddEdge(e1);
        graph.AddEdge(e2);
        graph.AddEdge(e3);
        graph.AddEdge(e4);

        var result = graph.PrimMinimumSpanningForest(edge => edge.Weight);

        await Assert.That(result.Edges).IsEquivalentTo([e1, e2, e3], CollectionOrdering.Matching);
        await Assert.That(result.TotalWeight).IsEqualTo(3d);
    }
}
