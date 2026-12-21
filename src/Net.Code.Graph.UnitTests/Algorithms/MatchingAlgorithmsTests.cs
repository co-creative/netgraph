using Net.Code.Graph.Algorithms.Matching;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class MatchingAlgorithmsTests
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
    public async Task Greedy_maximal_matching_returns_deterministic_result_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);
        var v5 = new VertexId(5);

        var e1 = new StructEdge(v1, v2);
        var e2 = new StructEdge(v2, v3);
        var e3 = new StructEdge(v3, v4);
        var e4 = new StructEdge(v4, v5);
        var e5 = new StructEdge(v1, v5);

        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            e1,
            e2,
            e3,
            e4,
            e5
        ]);

        var result = graph.GreedyMaximalMatching();

        await Assert.That(result.Edges).IsEquivalentTo([e1, e3], CollectionOrdering.Matching);
        await Assert.That(result.Size).IsEqualTo(2);
        await Assert.That(result.MatchedVertices).IsEquivalentTo([v1, v2, v3, v4], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Greedy_maximal_matching_supports_class_vertices_and_edges_through_facade()
    {
        var u1 = new VertexNode("U1");
        var u2 = new VertexNode("U2");
        var u3 = new VertexNode("U3");
        var v1 = new VertexNode("V1");
        var v2 = new VertexNode("V2");
        var v3 = new VertexNode("V3");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(u1, v1),
            new(u1, v2),
            new(u2, v2),
            new(u2, v3),
            new(u3, v1),
            new(u3, v3)
        ]);

        var result = graph.Algorithms().Matching().GreedyMaximal();

        await Assert.That(result.Size).IsEqualTo(3);
        await Assert.That(result.Edges.Select(edge => $"{edge.Source.Id}-{edge.Target.Id}").ToArray()).IsEquivalentTo(["U1-V1", "U2-V2", "U3-V3"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Hopcroft_karp_returns_maximum_bipartite_matching_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);
        var v5 = new VertexId(5);
        var v6 = new VertexId(6);

        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(v1, v4),
            new(v1, v5),
            new(v2, v4),
            new(v2, v6),
            new(v3, v5),
            new(v3, v6)
        ]);

        var result = graph.HopcroftKarpMaximumBipartiteMatching(vertex => vertex.Value <= 3);

        await Assert.That(result.Size).IsEqualTo(3);
        await Assert.That(result.Edges.Select(edge => $"{edge.Source.Value}-{edge.Target.Value}").ToArray()).IsEquivalentTo(["1-4", "2-6", "3-5"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Hopcroft_karp_supports_class_vertices_and_edges_through_facade()
    {
        var u1 = new VertexNode("U1");
        var u2 = new VertexNode("U2");
        var u3 = new VertexNode("U3");
        var v1 = new VertexNode("V1");
        var v2 = new VertexNode("V2");
        var v3 = new VertexNode("V3");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(u1, v1),
            new(u1, v2),
            new(u2, v2),
            new(u2, v3),
            new(u3, v1),
            new(u3, v3)
        ]);

        var result = graph
            .Algorithms()
            .Matching()
            .HopcroftKarp(vertex => vertex.Id.StartsWith("U", StringComparison.Ordinal));

        await Assert.That(result.Size).IsEqualTo(3);
        await Assert.That(result.Edges.Select(edge => $"{edge.Source.Id}-{edge.Target.Id}").ToArray()).IsEquivalentTo(["U1-V1", "U2-V2", "U3-V3"], CollectionOrdering.Matching);
    }

    [Test]
    public void Hopcroft_karp_rejects_non_bipartite_partition_definition()
    {
        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(new VertexId(1), new VertexId(2)),
            new(new VertexId(2), new VertexId(3))
        ]);

        Assert.ThrowsExactly<ArgumentException>(() => graph.HopcroftKarpMaximumBipartiteMatching(_ => true));
    }
}
