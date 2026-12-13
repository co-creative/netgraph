namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// The Eulerian traversal on the core must report the same existence flags and the same vertex and edge sequences
/// as the frozen <see cref="LegacyEulerian"/>, on circuits, paths, disconnected and non-Eulerian multigraphs.
/// </summary>
public sealed class EulerianDifferentialTests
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
    public void The_shapes_cover_circuits_paths_and_graphs_without_a_traversal()
    {
        var outcomes = Enumerable.Range(0, 150)
            .Select(seed => GraphShape.Eulerian(seed).ToUndirected(VertexKinds.Int).EulerianTraversal())
            .Select(result => (result.HasEulerianPath, result.HasEulerianCircuit))
            .ToHashSet();

        Assert.Contains((true, true), outcomes);
        Assert.Contains((true, false), outcomes);
        Assert.Contains((false, false), outcomes);
    }

    private static void AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        Check(GraphShape.Eulerian(seed).ToUndirected(kind));
        Check(GraphShape.Create(seed).ToUndirected(kind));

        void Check(UndirectedGraph<TVertex, WEdge<TVertex>> graph)
        {
            var expected = LegacyEulerian.EulerianTraversal(graph);
            var actual = graph.EulerianTraversal();
            Assert.Equal(expected.HasEulerianPath, actual.HasEulerianPath);
            Assert.Equal(expected.HasEulerianCircuit, actual.HasEulerianCircuit);
            Assert.Equal(expected.VertexPath, actual.VertexPath, kind.Comparer);
            Assert.Equal(expected.EdgePath, actual.EdgePath);
        }
    }
}
