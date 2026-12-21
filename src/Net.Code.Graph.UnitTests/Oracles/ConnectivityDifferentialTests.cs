namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// The iterative articulation point and bridge analysis must agree with the frozen recursive
/// <see cref="LegacyConnectivity"/> on undirected multigraphs, in the same order.
/// </summary>
public sealed class ConnectivityDifferentialTests
{
    public static List<int> SeedData() => DifferentialTests.SeedData();

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Int_vertices_agree_with_oracle(int seed) => await AssertAgreement(GraphShape.Create(seed), VertexKinds.Int);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task String_vertices_agree_with_oracle(int seed) => await AssertAgreement(GraphShape.Create(seed), VertexKinds.String);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Struct_vertices_agree_with_oracle(int seed) => await AssertAgreement(GraphShape.Create(seed), VertexKinds.Struct);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Class_vertices_with_comparer_agree_with_oracle(int seed) => await AssertAgreement(GraphShape.Create(seed), VertexKinds.Class);

    [Test]
    public async Task Deep_paths_do_not_overflow_the_stack()
    {
        const int length = 200_000;
        var path = Graph.CreateUndirected<int>([.. Enumerable.Range(0, length - 1).Select(i => new Edge<int>(i, i + 1))]);

        var result = path.AnalyzeConnectivity();

        await Assert.That(result.ArticulationPoints.Count).IsEqualTo(length - 2);
        await Assert.That(result.Bridges.Count).IsEqualTo(length - 1);
    }

    private static async Task AssertAgreement<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var random = new Random(shape.Seed);
        var graph = Graph.CreateUndirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
        foreach (var id in shape.IsolatedFirst)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        foreach (var (source, target, weight) in shape.Edges)
        {
            graph.AddEdge(new WEdge<TVertex>(kind.Map(source, random), kind.Map(target, random), weight));
        }

        for (var id = 0; id < shape.VertexCount; id++)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        var expected = LegacyConnectivity.AnalyzeConnectivity(graph);
        var actual = graph.AnalyzeConnectivity();
        await Assert.That(actual.ArticulationPoints).IsEquivalentTo(expected.ArticulationPoints, kind.Comparer, CollectionOrdering.Matching);
        await Assert.That(actual.Bridges).IsEquivalentTo(expected.Bridges, CollectionOrdering.Matching);
    }
}
