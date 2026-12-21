namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Greedy coloring on the core must assign the same colors, in the same order, as the frozen
/// <see cref="LegacyColoring"/>, and reject self-loops the same way.
/// </summary>
public sealed class ColoringDifferentialTests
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

    private static async Task AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var shape = GraphShape.Create(seed);
        await Check(shape.WithoutSelfLoops().ToUndirected(kind));
        await Check(shape.ToUndirected(kind));

        static async Task Check(UndirectedGraph<TVertex, WEdge<TVertex>> graph) =>
            await Outcome.AssertSame(
                () => LegacyColoring.GreedyColoring(graph),
                () => graph.GreedyColoring(),
                async (expected, actual) =>
                {
                    await Assert.That(actual.Colors.ToArray()).IsEquivalentTo(expected.Colors.ToArray(), CollectionOrdering.Matching);
                    await Assert.That(actual.ColorCount).IsEqualTo(expected.ColorCount);
                });
    }
}
