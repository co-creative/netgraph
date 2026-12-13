namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// The iterative articulation point and bridge analysis must agree with the frozen recursive
/// <see cref="LegacyConnectivity"/> on undirected multigraphs, in the same order.
/// </summary>
public sealed class ConnectivityDifferentialTests
{
    public static TheoryData<int> SeedData() => DifferentialTests.SeedData();

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Int_vertices_agree_with_oracle(int seed) => AssertAgreement(GraphShape.Create(seed), VertexKinds.Int);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void String_vertices_agree_with_oracle(int seed) => AssertAgreement(GraphShape.Create(seed), VertexKinds.String);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Struct_vertices_agree_with_oracle(int seed) => AssertAgreement(GraphShape.Create(seed), VertexKinds.Struct);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Class_vertices_with_comparer_agree_with_oracle(int seed) => AssertAgreement(GraphShape.Create(seed), VertexKinds.Class);

    [Fact]
    public void Deep_paths_do_not_overflow_the_stack()
    {
        const int length = 200_000;
        var path = Graph.CreateUndirected<int>([.. Enumerable.Range(0, length - 1).Select(i => new Net.Code.Graph.Structures.Edge<int>(i, i + 1))]);

        var result = path.AnalyzeConnectivity();

        Assert.Equal(length - 2, result.ArticulationPoints.Count);
        Assert.Equal(length - 1, result.Bridges.Count);
    }

    private static void AssertAgreement<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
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

        Assert.Equal(expected.ArticulationPoints, actual.ArticulationPoints, kind.Comparer);
        Assert.Equal(expected.Bridges, actual.Bridges);
    }
}
