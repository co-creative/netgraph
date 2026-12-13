namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Greedy coloring on the core must assign the same colors, in the same order, as the frozen
/// <see cref="LegacyColoring"/>, and reject self-loops the same way.
/// </summary>
public sealed class ColoringDifferentialTests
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

    private static void AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var shape = GraphShape.Create(seed);
        Check(shape.WithoutSelfLoops().ToUndirected(kind));
        Check(shape.ToUndirected(kind));

        static void Check(UndirectedGraph<TVertex, WEdge<TVertex>> graph) =>
            Outcome.AssertSame(
                () => LegacyColoring.GreedyColoring(graph),
                () => graph.GreedyColoring(),
                (expected, actual) =>
                {
                    Assert.Equal(expected.Colors.ToArray(), actual.Colors.ToArray());
                    Assert.Equal(expected.ColorCount, actual.ColorCount);
                });
    }
}
