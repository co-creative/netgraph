using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class BellmanFordTests
{
    private readonly record struct VertexId(int Value);

    private sealed class WeightedEdge(VertexId source, VertexId target, double weight) : IEdge<VertexId>
    {
        public VertexId Source { get; } = source;

        public VertexId Target { get; } = target;

        public double Weight { get; } = weight;
    }

    [Test]
    public async Task Bellman_ford_supports_negative_edges_without_negative_cycles()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        graph.AddEdge(new WeightedEdge(v1, v2, 4));
        graph.AddEdge(new WeightedEdge(v1, v3, 5));
        graph.AddEdge(new WeightedEdge(v2, v3, -2));
        graph.AddEdge(new WeightedEdge(v3, v4, 3));

        var result = graph.BellmanFord(v1, edge => edge.Weight);

        await Assert.That(result.HasNegativeCycle).IsFalse();
        await Assert.That(result.TryGetPath(v4, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([v1, v2, v3, v4], CollectionOrdering.Matching);
        await Assert.That(result.DistanceTo(v4)).IsEqualTo(5d);
    }

    [Test]
    public async Task Bellman_ford_detects_negative_cycle()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);

        graph.AddEdge(new WeightedEdge(v1, v2, 1));
        graph.AddEdge(new WeightedEdge(v2, v3, -2));
        graph.AddEdge(new WeightedEdge(v3, v2, -2));

        var result = graph.BellmanFord(v1, edge => edge.Weight);

        await Assert.That(result.HasNegativeCycle).IsTrue();
        await Assert.That(result.NegativeCycleVertices).IsNotEmpty();
    }
}
