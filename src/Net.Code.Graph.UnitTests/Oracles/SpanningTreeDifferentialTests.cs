using Net.Code.Graph.Algorithms.SpanningTrees;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Randomized differential tests: Kruskal and Prim must choose the same edges, in the same order, with the same
/// total and component count as the frozen <see cref="LegacySpanningTrees"/>, on undirected multigraphs with
/// parallel edges, self-loops, equal weights and isolated vertices.
/// </summary>
public sealed class SpanningTreeDifferentialTests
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
            graph.AddEdge(new WEdge<TVertex>(kind.Map(source, random), kind.Map(target, random), weight - 1));
        }

        for (var id = 0; id < shape.VertexCount; id++)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        Check(LegacySpanningTrees.Kruskal(graph, e => e.Weight), graph.KruskalMinimumSpanningForest(e => (double)e.Weight));
        Check(LegacySpanningTrees.Prim(graph, e => e.Weight), graph.PrimMinimumSpanningForest(e => (double)e.Weight));

        var integral = graph.KruskalMinimumSpanningForest(e => e.Weight);
        Assert.Equal(LegacySpanningTrees.Kruskal(graph, e => e.Weight).TotalWeight, integral.TotalWeight);

        static void Check(
            (List<WEdge<TVertex>> Edges, double TotalWeight, int ComponentCount, int VertexCount) expected,
            MinimumSpanningForestResult<TVertex, WEdge<TVertex>, double> actual)
        {
            Assert.Equal(expected.Edges, actual.Edges);
            Assert.Equal(expected.TotalWeight, actual.TotalWeight);
            Assert.Equal(expected.ComponentCount, actual.ComponentCount);
            Assert.Equal(expected.VertexCount, actual.VertexCount);
        }
    }
}
