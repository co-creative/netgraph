using Net.Code.Graph.Algorithms.Flow;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Edmonds-Karp on the core must find the same flow value, edge flows, minimum cut and partitions, in the same order,
/// as the frozen <see cref="LegacyFlow"/>, and fail the same way on invalid arguments and capacities.
/// </summary>
public sealed class FlowDifferentialTests
{
    public static List<int> SeedData() => DifferentialTests.SeedData();

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Int_vertices_agree_with_oracle(int seed) => await AssertAgreement(seed, VertexKinds.Int);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task String_vertices_agree_with_oracle(int seed) => await AssertAgreement(seed, VertexKinds.String);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Struct_vertices_agree_with_oracle(int seed) => await AssertAgreement(seed, VertexKinds.Struct);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Class_vertices_with_comparer_agree_with_oracle(int seed) => await AssertAgreement(seed, VertexKinds.Class);

    [Test]
    public async Task A_canceled_token_stops_the_search()
    {
        var graph = Graph.CreateDirected<int>([(0, 1), (1, 2)]);

        await Assert.That(() => graph.EdmondsKarpMaxFlow(0, 2, _ => 1d, new CancellationToken(canceled: true))).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Partitions_use_the_graph_comparer_for_an_equal_but_distinct_source()
    {
        var graph = Graph.CreateDirected<Node, WEdge<Node>>(NodeNameComparer.Instance);
        var a = new Node("a");
        var b = new Node("b");
        var c = new Node("c");
        graph.AddEdge(new WEdge<Node>(a, b, 1));
        graph.AddEdge(new WEdge<Node>(b, c, 2));

        var result = graph.EdmondsKarpMaxFlow(new Node("A"), c, e => e.Weight);

        await Assert.That(result.MaxFlow).IsEqualTo(1d);
        await Assert.That(result.SourcePartition).IsEquivalentTo([a], CollectionOrdering.Matching);
        await Assert.That(result.SinkPartition).IsEquivalentTo([b, c], CollectionOrdering.Matching);
        await Assert.That(result.MinCutEdges).IsEquivalentTo([new WEdge<Node>(a, b, 1)], CollectionOrdering.Matching);
    }

    private static async Task AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var shape = GraphShape.Create(seed);
        var graph = shape.ToDirected(kind);
        var random = new Random(seed);
        var source = kind.Map(random.Next(shape.VertexCount), random);
        var sink = kind.Map(random.Next(shape.VertexCount), random);

        // Thirds make the capacities inexact in binary; one shape in ten has a negative or non-finite capacity.
        Func<WEdge<TVertex>, double> capacity = (seed % 10) switch
        {
            0 => e => e.Weight - 1,
            1 => e => e.Weight == 4 ? double.NaN : e.Weight,
            _ => e => e.Weight / 3d,
        };

        await Outcome.AssertSame(
            () => LegacyFlow.EdmondsKarpMaxFlow(graph, source, sink, capacity),
            () => graph.EdmondsKarpMaxFlow(source, sink, capacity),
            async (expected, actual) =>
            {
                await Assert.That(actual.MaxFlow).IsEqualTo(expected.MaxFlow);
                await Assert.That(actual.EdgeFlows).IsEquivalentTo(expected.EdgeFlows, CollectionOrdering.Matching);
                await Assert.That(actual.MinCutEdges).IsEquivalentTo(expected.MinCutEdges, CollectionOrdering.Matching);
                await Assert.That(actual.SourcePartition).IsEquivalentTo(expected.SourcePartition, kind.Comparer, CollectionOrdering.Matching);
                await Assert.That(actual.SinkPartition).IsEquivalentTo(expected.SinkPartition, kind.Comparer, CollectionOrdering.Matching);
            });
    }
}
