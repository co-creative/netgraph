using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class AllPairsShortestPathAlgorithmsTests
{
    private readonly record struct VertexId(int Value);

    private sealed record VertexNode(string Id);

    private readonly record struct WeightedStructEdge(VertexId Source, VertexId Target, double Weight) : IEdge<VertexId>;

    private sealed class WeightedNodeEdge(VertexNode source, VertexNode target, double weight) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;

        public double Weight { get; } = weight;
    }

    [Test]
    public async Task FloydWarshall_returns_expected_distances_and_paths()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 2));
        graph.AddEdge(new WeightedStructEdge(v1, v3, 10));
        graph.AddEdge(new WeightedStructEdge(v2, v3, 3));
        graph.AddEdge(new WeightedStructEdge(v3, v4, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v4, 10));

        var result = graph.FloydWarshall(edge => edge.Weight);

        await Assert.That(result.HasNegativeCycle).IsFalse();
        await Assert.That(result.DistanceBetween(v1, v1)).IsEqualTo(0d);
        await Assert.That(result.DistanceBetween(v1, v3)).IsEqualTo(5d);
        await Assert.That(result.DistanceBetween(v1, v4)).IsEqualTo(6d);
        await Assert.That(result.TryGetPath(v1, v4, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([v1, v2, v3, v4], CollectionOrdering.Matching);
    }

    [Test]
    public async Task All_pairs_paths_carry_the_cheaper_of_parallel_edges_and_the_cost()
    {
        var a = new VertexId(1);
        var b = new VertexId(2);
        var c = new VertexId(3);
        var expensive = new WeightedStructEdge(a, b, 5);
        var cheap = new WeightedStructEdge(a, b, 1);
        var last = new WeightedStructEdge(b, c, 2);
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>([expensive, cheap, last]);

        foreach (var result in new[] { graph.FloydWarshall(e => e.Weight), graph.Johnson(e => e.Weight) })
        {
            var path = result.PathBetween(a, c);

            await Assert.That(path).IsNotNull();
            await Assert.That(path.Vertices).IsEquivalentTo([a, b, c], CollectionOrdering.Matching);
            await Assert.That(path.Edges).IsEquivalentTo([cheap, last], CollectionOrdering.Matching);
            await Assert.That(path.Cost).IsEqualTo(3d);

            var self = result.PathBetween(b, b);
            await Assert.That(self).IsNotNull();
            await Assert.That(self.Vertices).IsEquivalentTo([b], CollectionOrdering.Matching);
            await Assert.That(self.Edges).IsEmpty();
            await Assert.That(result.PathBetween(c, a)).IsNull();
        }
    }

    [Test]
    public async Task FloydWarshall_marks_negative_cycle_when_present()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, -2));
        graph.AddEdge(new WeightedStructEdge(v3, v1, -2));

        var result = graph.FloydWarshall(edge => edge.Weight);

        await Assert.That(result.HasNegativeCycle).IsTrue();
    }

    [Test]
    public async Task Johnson_supports_negative_edges_without_negative_cycle()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, -2));
        graph.AddEdge(new WeightedStructEdge(v3, v4, 2));
        graph.AddEdge(new WeightedStructEdge(v1, v4, 10));

        var result = graph.Johnson(edge => edge.Weight);

        await Assert.That(result.HasNegativeCycle).IsFalse();
        await Assert.That(result.DistanceBetween(v1, v4)).IsEqualTo(1d);
        await Assert.That(result.TryGetPath(v1, v4, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([v1, v2, v3, v4], CollectionOrdering.Matching);
    }

    [Test]
    public void Johnson_throws_for_negative_cycle()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, -4));
        graph.AddEdge(new WeightedStructEdge(v3, v1, 1));

        Assert.ThrowsExactly<InvalidOperationException>(() => graph.Johnson(edge => edge.Weight));
    }

    [Test]
    public async Task Johnson_supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateDirected<VertexNode, WeightedNodeEdge>();
        graph.AddEdge(new WeightedNodeEdge(a, b, 2));
        graph.AddEdge(new WeightedNodeEdge(b, c, 3));

        var result = graph.Johnson(edge => edge.Weight);

        await Assert.That(result.DistanceBetween(a, c)).IsEqualTo(5d);
        await Assert.That(result.TryGetPath(a, c, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([a, b, c], CollectionOrdering.Matching);
    }
}
