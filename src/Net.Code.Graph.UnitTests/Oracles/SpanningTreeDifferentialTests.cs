using Net.Code.Graph.Algorithms.SpanningTrees;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Randomized differential tests: Kruskal and Prim must choose the same edges, in the same order, with the same
/// total and component count as the frozen <see cref="LegacySpanningTrees"/>, on undirected multigraphs with
/// parallel edges, self-loops, equal weights and isolated vertices.
/// </summary>
public sealed class SpanningTreeDifferentialTests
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
            graph.AddEdge(new WEdge<TVertex>(kind.Map(source, random), kind.Map(target, random), weight - 1));
        }

        for (var id = 0; id < shape.VertexCount; id++)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        await Check(LegacySpanningTrees.Kruskal(graph, e => e.Weight), graph.KruskalMinimumSpanningForest(e => (double)e.Weight));
        await Check(LegacySpanningTrees.Prim(graph, e => e.Weight), graph.PrimMinimumSpanningForest(e => (double)e.Weight));

        var integral = graph.KruskalMinimumSpanningForest(e => e.Weight);
        await Assert.That(integral.TotalWeight).IsEqualTo(LegacySpanningTrees.Kruskal(graph, e => e.Weight).TotalWeight);

        static async Task Check(
            (List<WEdge<TVertex>> Edges, double TotalWeight, int ComponentCount, int VertexCount) expected,
            MinimumSpanningForestResult<TVertex, WEdge<TVertex>, double> actual)
        {
            await Assert.That(actual.Edges).IsEquivalentTo(expected.Edges, CollectionOrdering.Matching);
            await Assert.That(actual.TotalWeight).IsEqualTo(expected.TotalWeight);
            await Assert.That(actual.ComponentCount).IsEqualTo(expected.ComponentCount);
            await Assert.That(actual.VertexCount).IsEqualTo(expected.VertexCount);
        }
    }
}
