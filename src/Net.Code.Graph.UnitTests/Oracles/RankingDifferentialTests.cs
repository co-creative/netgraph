using Net.Code.Graph.Algorithms.Ranking;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// PageRank, closeness and betweenness on the core must equal the frozen <see cref="LegacyRanking"/> bit for bit, in
/// the same order, on the sequential and on the parallel path.
/// </summary>
public sealed class RankingDifferentialTests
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

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Parallel_centrality_on_larger_graphs_equals_the_oracle(int seed)
    {
        // Several hundred sources span several batches of dependency rows.
        var shape = GraphShape.Sized(seed, vertexCount: 600, averageDegree: 2);
        var directed = shape.ToDirected(VertexKinds.Int);
        var undirected = shape.ToUndirected(VertexKinds.Int);

        AssertSame(LegacyRanking.CentralityMetrics(directed), Centrality(directed, parallel: true));
        AssertSame(LegacyRanking.CentralityMetrics(undirected), Centrality(undirected, parallel: true));
    }

    [Fact]
    public void Parallel_PageRank_on_a_larger_graph_equals_the_oracle()
    {
        // More vertices than one range of targets, with sinks and parallel edges.
        var shape = GraphShape.Sized(seed: 5, vertexCount: 10_000, averageDegree: 3);
        var directed = shape.ToDirected(VertexKinds.Int);
        var undirected = shape.ToUndirected(VertexKinds.Int);

        AssertSame(LegacyRanking.PageRank(directed), PageRank(directed, null, parallel: true));
        AssertSame(LegacyRanking.PageRank(undirected), PageRank(undirected, null, parallel: true));
    }

    [Fact]
    public void A_canceled_token_stops_PageRank_and_centrality()
    {
        var graph = Graph.CreateDirected<int>([(0, 1), (1, 2), (2, 0)]);
        var canceled = new CancellationToken(canceled: true);

        Assert.ThrowsAny<OperationCanceledException>(() => graph.PageRank(cancellationToken: canceled));
        Assert.ThrowsAny<OperationCanceledException>(() => graph.CentralityMetrics(canceled));
        Assert.ThrowsAny<OperationCanceledException>(
            () => RankingExtensions.PageRank(Topology<int, Edge<int>>.Of(graph), null, canceled, parallel: true));
        Assert.ThrowsAny<OperationCanceledException>(
            () => RankingExtensions.CentralityMetrics(Topology<int, Edge<int>>.Of(graph), canceled, parallel: true));
    }

    private static PageRankResult<TVertex> PageRank<TVertex>(IReadOnlyDirectedGraph<TVertex, WEdge<TVertex>> graph, PageRankOptions<TVertex>? options, bool parallel)
        where TVertex : notnull =>
        RankingExtensions.PageRank(Topology<TVertex, WEdge<TVertex>>.Of(graph), options, default, parallel);

    private static PageRankResult<TVertex> PageRank<TVertex>(IReadOnlyUndirectedGraph<TVertex, WEdge<TVertex>> graph, PageRankOptions<TVertex>? options, bool parallel)
        where TVertex : notnull =>
        RankingExtensions.PageRank(Topology<TVertex, WEdge<TVertex>>.Of(graph), options, default, parallel);

    private static CentralityMetricsResult<TVertex> Centrality<TVertex>(IReadOnlyDirectedGraph<TVertex, WEdge<TVertex>> graph, bool parallel)
        where TVertex : notnull =>
        RankingExtensions.CentralityMetrics(Topology<TVertex, WEdge<TVertex>>.Of(graph), default, parallel);

    private static CentralityMetricsResult<TVertex> Centrality<TVertex>(IReadOnlyUndirectedGraph<TVertex, WEdge<TVertex>> graph, bool parallel)
        where TVertex : notnull =>
        RankingExtensions.CentralityMetrics(Topology<TVertex, WEdge<TVertex>>.Of(graph), default, parallel);

    private static void AssertSame<TVertex>((Dictionary<TVertex, double> Scores, int IterationCount, bool Converged) expected, PageRankResult<TVertex> actual)
        where TVertex : notnull
    {
        Assert.Equal(expected.Scores.ToArray(), actual.Scores.ToArray());
        Assert.Equal(expected.IterationCount, actual.IterationCount);
        Assert.Equal(expected.Converged, actual.Converged);
    }

    private static void AssertSame<TVertex>((Dictionary<TVertex, double> Closeness, Dictionary<TVertex, double> Betweenness) expected, CentralityMetricsResult<TVertex> actual)
        where TVertex : notnull
    {
        Assert.Equal(expected.Closeness.ToArray(), actual.Closeness.ToArray());
        Assert.Equal(expected.Betweenness.ToArray(), actual.Betweenness.ToArray());
    }

    private static void AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var shape = GraphShape.Create(seed);
        var directed = shape.ToDirected(kind);
        var undirected = shape.ToUndirected(kind);

        // Default options, a few iterations that stop before convergence, other damping factors, and invalid options.
        PageRankOptions<TVertex>? options = (seed % 6) switch
        {
            0 => null,
            1 => new() { MaxIterations = 3 },
            2 => new() { DampingFactor = 0.5, Tolerance = 1e-12 },
            3 => new() { DampingFactor = 1 },
            4 => new() { DampingFactor = 0 },
            _ => (seed / 6 % 4) switch
            {
                0 => new() { DampingFactor = double.NaN },
                1 => new() { MaxIterations = 0 },
                2 => new() { Tolerance = double.PositiveInfinity },
                _ => new() { DampingFactor = 0.7 },
            },
        };

        foreach (var parallel in new[] { false, true })
        {
            Outcome.AssertSame(() => LegacyRanking.PageRank(directed, options), () => PageRank(directed, options, parallel), AssertSame);
            Outcome.AssertSame(() => LegacyRanking.PageRank(undirected, options), () => PageRank(undirected, options, parallel), AssertSame);
            AssertSame(LegacyRanking.CentralityMetrics(directed), Centrality(directed, parallel));
            AssertSame(LegacyRanking.CentralityMetrics(undirected), Centrality(undirected, parallel));
        }

        Outcome.AssertSame(() => LegacyRanking.PageRank(directed, options), () => directed.PageRank(options), AssertSame);
        AssertSame(LegacyRanking.CentralityMetrics(undirected), undirected.CentralityMetrics());
    }
}
