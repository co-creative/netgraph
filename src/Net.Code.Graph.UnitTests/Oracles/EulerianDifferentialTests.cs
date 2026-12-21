namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// The Eulerian traversal on the core must report the same existence flags and the same vertex and edge sequences
/// as the frozen <see cref="LegacyEulerian"/>, on circuits, paths, disconnected and non-Eulerian multigraphs.
/// </summary>
public sealed class EulerianDifferentialTests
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
    public async Task The_shapes_cover_circuits_paths_and_graphs_without_a_traversal()
    {
        var outcomes = Enumerable.Range(0, 150)
            .Select(seed => GraphShape.Eulerian(seed).ToUndirected(VertexKinds.Int).EulerianTraversal())
            .Select(result => (result.HasEulerianPath, result.HasEulerianCircuit))
            .ToHashSet();

        await Assert.That(outcomes).Contains((true, true));
        await Assert.That(outcomes).Contains((true, false));
        await Assert.That(outcomes).Contains((false, false));
    }

    private static async Task AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        await Check(GraphShape.Eulerian(seed).ToUndirected(kind));
        await Check(GraphShape.Create(seed).ToUndirected(kind));

        async Task Check(UndirectedGraph<TVertex, WEdge<TVertex>> graph)
        {
            var expected = LegacyEulerian.EulerianTraversal(graph);
            var actual = graph.EulerianTraversal();
            await Assert.That(actual.HasEulerianPath).IsEqualTo(expected.HasEulerianPath);
            await Assert.That(actual.HasEulerianCircuit).IsEqualTo(expected.HasEulerianCircuit);
            await Assert.That(actual.VertexPath).IsEquivalentTo(expected.VertexPath, kind.Comparer, CollectionOrdering.Matching);
            await Assert.That(actual.EdgePath).IsEquivalentTo(expected.EdgePath, CollectionOrdering.Matching);
        }
    }
}
