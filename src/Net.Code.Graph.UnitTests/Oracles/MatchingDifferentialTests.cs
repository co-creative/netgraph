namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Greedy and Hopcroft-Karp matching on the core must choose the same edges and report the same vertices, in the same
/// order, as the frozen <see cref="LegacyMatching"/>, and reject edges inside a partition the same way.
/// </summary>
public sealed class MatchingDifferentialTests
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
    public async Task Long_augmenting_paths_do_not_overflow_the_stack()
    {
        // Left vertices are even, right vertices odd. Every left vertex 2i first takes its right vertex 2i + 1, so the
        // last left vertex is left free, and the only augmenting path runs back along the whole chain to vertex -1.
        const int length = 100_000;
        var graph = Graph.CreateUndirected<int>();
        for (var i = 0; i < length; i++)
        {
            graph.AddEdge(new Edge<int>(2 * i, (2 * i) + 1));
        }

        for (var i = 1; i <= length; i++)
        {
            graph.AddEdge(new Edge<int>(2 * i, (2 * i) - 1));
        }

        graph.AddEdge(new Edge<int>(0, -1));

        var matching = graph.HopcroftKarpMaximumBipartiteMatching(v => v % 2 == 0);

        await Assert.That(matching.Size).IsEqualTo(length + 1);
    }

    [Test]
    public async Task A_canceled_token_stops_Hopcroft_Karp()
    {
        var graph = Graph.CreateUndirected<int>([(0, 1), (2, 3)]);

        await Assert.That(() => graph.HopcroftKarpMaximumBipartiteMatching(v => v % 2 == 0, new CancellationToken(canceled: true))).Throws<OperationCanceledException>();
    }

    private static async Task AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var greedy = GraphShape.Create(seed).ToUndirected(kind);
        var expectedGreedy = LegacyMatching.GreedyMaximalMatching(greedy);
        var actualGreedy = greedy.GreedyMaximalMatching();
        await Assert.That(actualGreedy.Edges).IsEquivalentTo(expectedGreedy.Edges, CollectionOrdering.Matching);
        await Assert.That(actualGreedy.MatchedVertices).IsEquivalentTo(expectedGreedy.MatchedVertices, kind.Comparer, CollectionOrdering.Matching);

        var (shape, leftCount) = GraphShape.Bipartite(seed);
        var graph = shape.ToUndirected(kind);
        var random = new Random(seed);
        var left = new HashSet<TVertex>(Enumerable.Range(0, leftCount).Select(id => kind.Map(id, random)), kind.Comparer);
        await Outcome.AssertSame(
            () => LegacyMatching.HopcroftKarpMaximumBipartiteMatching(graph, left.Contains),
            () => graph.HopcroftKarpMaximumBipartiteMatching(left.Contains),
            async (expected, actual) =>
            {
                await Assert.That(actual.Edges).IsEquivalentTo(expected.Edges, CollectionOrdering.Matching);
                await Assert.That(actual.MatchedVertices).IsEquivalentTo(expected.MatchedVertices, kind.Comparer, CollectionOrdering.Matching);
            });
    }
}
