namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Greedy and Hopcroft-Karp matching on the core must choose the same edges and report the same vertices, in the same
/// order, as the frozen <see cref="LegacyMatching"/>, and reject edges inside a partition the same way.
/// </summary>
public sealed class MatchingDifferentialTests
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
    public void Long_augmenting_paths_do_not_overflow_the_stack()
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

        Assert.Equal(length + 1, matching.Size);
    }

    [Fact]
    public void A_canceled_token_stops_Hopcroft_Karp()
    {
        var graph = Graph.CreateUndirected<int>([(0, 1), (2, 3)]);

        Assert.ThrowsAny<OperationCanceledException>(
            () => graph.HopcroftKarpMaximumBipartiteMatching(v => v % 2 == 0, new CancellationToken(canceled: true)));
    }

    private static void AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var greedy = GraphShape.Create(seed).ToUndirected(kind);
        var expectedGreedy = LegacyMatching.GreedyMaximalMatching(greedy);
        var actualGreedy = greedy.GreedyMaximalMatching();
        Assert.Equal(expectedGreedy.Edges, actualGreedy.Edges);
        Assert.Equal(expectedGreedy.MatchedVertices, actualGreedy.MatchedVertices, kind.Comparer);

        var (shape, leftCount) = GraphShape.Bipartite(seed);
        var graph = shape.ToUndirected(kind);
        var random = new Random(seed);
        var left = new HashSet<TVertex>(Enumerable.Range(0, leftCount).Select(id => kind.Map(id, random)), kind.Comparer);
        Outcome.AssertSame(
            () => LegacyMatching.HopcroftKarpMaximumBipartiteMatching(graph, left.Contains),
            () => graph.HopcroftKarpMaximumBipartiteMatching(left.Contains),
            (expected, actual) =>
            {
                Assert.Equal(expected.Edges, actual.Edges);
                Assert.Equal(expected.MatchedVertices, actual.MatchedVertices, kind.Comparer);
            });
    }
}
