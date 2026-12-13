using Net.Code.Graph.Algorithms.Flow;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Edmonds-Karp on the core must find the same flow value, edge flows, minimum cut and partitions, in the same order,
/// as the frozen <see cref="LegacyFlow"/>, and fail the same way on invalid arguments and capacities.
/// </summary>
public sealed class FlowDifferentialTests
{
    public static TheoryData<int> SeedData() => DifferentialTests.SeedData();

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Int_vertices_agree_with_oracle(int seed) => AssertAgreement(seed, VertexKinds.Int);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void String_vertices_agree_with_oracle(int seed) => AssertAgreement(seed, VertexKinds.String);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Struct_vertices_agree_with_oracle(int seed) => AssertAgreement(seed, VertexKinds.Struct);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Class_vertices_with_comparer_agree_with_oracle(int seed) => AssertAgreement(seed, VertexKinds.Class);

    [Fact]
    public void A_canceled_token_stops_the_search()
    {
        var graph = Graph.CreateDirected<int>([(0, 1), (1, 2)]);

        Assert.ThrowsAny<OperationCanceledException>(
            () => graph.EdmondsKarpMaxFlow(0, 2, _ => 1d, new CancellationToken(canceled: true)));
    }

    [Fact]
    public void Partitions_use_the_graph_comparer_for_an_equal_but_distinct_source()
    {
        var graph = Graph.CreateDirected<Node, WEdge<Node>>(NodeNameComparer.Instance);
        var a = new Node("a");
        var b = new Node("b");
        var c = new Node("c");
        graph.AddEdge(new WEdge<Node>(a, b, 1));
        graph.AddEdge(new WEdge<Node>(b, c, 2));

        var result = graph.EdmondsKarpMaxFlow(new Node("A"), c, e => e.Weight);

        Assert.Equal(1d, result.MaxFlow);
        Assert.Equal([a], result.SourcePartition);
        Assert.Equal([b, c], result.SinkPartition);
        Assert.Equal([new WEdge<Node>(a, b, 1)], result.MinCutEdges);
    }

    private static void AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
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

        Outcome.AssertSame(
            () => LegacyFlow.EdmondsKarpMaxFlow(graph, source, sink, capacity),
            () => graph.EdmondsKarpMaxFlow(source, sink, capacity),
            (expected, actual) =>
            {
                Assert.Equal(expected.MaxFlow, actual.MaxFlow);
                Assert.Equal(expected.EdgeFlows, actual.EdgeFlows);
                Assert.Equal(expected.MinCutEdges, actual.MinCutEdges);
                Assert.Equal(expected.SourcePartition, actual.SourcePartition, kind.Comparer);
                Assert.Equal(expected.SinkPartition, actual.SinkPartition, kind.Comparer);
            });
    }
}
