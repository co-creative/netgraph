using Net.Code.Graph.Algorithms.Ranking;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// PageRank, closeness and betweenness on the core must equal the frozen <see cref="LegacyRanking"/> bit for bit, in
/// the same order, on the sequential and on the parallel path.
/// </summary>
public sealed class RankingDifferentialTests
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
    [Arguments(1)]
    [Arguments(2)]
    public async Task Parallel_centrality_on_larger_graphs_equals_the_oracle(int seed)
    {
        // Several hundred sources span several batches of dependency rows.
        var shape = GraphShape.Sized(seed, vertexCount: 600, averageDegree: 2);
        var directed = shape.ToDirected(VertexKinds.Int);
        var undirected = shape.ToUndirected(VertexKinds.Int);

        await AssertSame(LegacyRanking.CentralityMetrics(directed), Centrality(directed, parallel: true));
        await AssertSame(LegacyRanking.CentralityMetrics(undirected), Centrality(undirected, parallel: true));
    }

    [Test]
    public async Task Parallel_PageRank_on_a_larger_graph_equals_the_oracle()
    {
        // More vertices than one range of targets, with sinks and parallel edges.
        var shape = GraphShape.Sized(seed: 5, vertexCount: 10_000, averageDegree: 3);
        var directed = shape.ToDirected(VertexKinds.Int);
        var undirected = shape.ToUndirected(VertexKinds.Int);

        await AssertSame(LegacyRanking.PageRank(directed), PageRank(directed, null, parallel: true));
        await AssertSame(LegacyRanking.PageRank(undirected), PageRank(undirected, null, parallel: true));
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(5)]
    [Arguments(3000)]
    public async Task Incoming_lists_do_not_depend_on_the_number_of_parts(int edgeCount)
    {
        const int n = 200;
        var random = new Random(edgeCount);
        // Squaring gives a few vertices most of the edges, so that parts start and end at the same vertex.
        var edges = Enumerable.Range(0, edgeCount)
            .Select(_ => (Source: (int)(n * Math.Pow(random.NextDouble(), 4)), Target: random.Next(n)))
            .OrderBy(edge => edge.Source).ToArray();
        var offsets = Enumerable.Range(0, n + 1).Select(v => edges.Count(edge => edge.Source < v)).ToArray();
        var neighbors = edges.Select(edge => edge.Target).ToArray();
        var expected = edges.OrderBy(edge => edge.Target).ThenBy(edge => edge.Source).Select(edge => edge.Source).ToArray();
        var expectedOffsets = Enumerable.Range(0, n + 1).Select(v => edges.Count(edge => edge.Target < v)).ToArray();

        foreach (var parts in (int[])[1, 2, 3, 7, 12, 64])
        {
            var (inOffsets, inSources) = RankingCore.Incoming(n, offsets, neighbors, parts, default);

            await Assert.That(inOffsets.SequenceEqual(expectedOffsets)).IsTrue().Because($"{parts} parts");
            await Assert.That(inSources.SequenceEqual(expected)).IsTrue().Because($"{parts} parts");
        }
    }

    [Test]
    public async Task A_canceled_token_stops_PageRank_and_centrality()
    {
        var graph = Graph.CreateDirected<int>([(0, 1), (1, 2), (2, 0)]);
        var canceled = new CancellationToken(canceled: true);

        await Assert.That(() => graph.PageRank(cancellationToken: canceled)).Throws<OperationCanceledException>();
        await Assert.That(() => graph.CentralityMetrics(canceled)).Throws<OperationCanceledException>();
        await Assert.That(() => RankingExtensions.PageRank(Topology<int, Edge<int>>.Of(graph), null, canceled, parallel: true)).Throws<OperationCanceledException>();
        await Assert.That(() => RankingExtensions.CentralityMetrics(Topology<int, Edge<int>>.Of(graph), canceled, parallel: true)).Throws<OperationCanceledException>();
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

    private static async Task AssertSame<TVertex>((Dictionary<TVertex, double> Scores, int IterationCount, bool Converged) expected, PageRankResult<TVertex> actual)
        where TVertex : notnull
    {
        await Assert.That(actual.Scores.ToArray()).IsEquivalentTo(expected.Scores.ToArray(), CollectionOrdering.Matching);
        await Assert.That(actual.IterationCount).IsEqualTo(expected.IterationCount);
        await Assert.That(actual.Converged).IsEqualTo(expected.Converged);
    }

    private static async Task AssertSame<TVertex>((Dictionary<TVertex, double> Closeness, Dictionary<TVertex, double> Betweenness) expected, CentralityMetricsResult<TVertex> actual)
        where TVertex : notnull
    {
        await Assert.That(actual.Closeness.ToArray()).IsEquivalentTo(expected.Closeness.ToArray(), CollectionOrdering.Matching);
        await Assert.That(actual.Betweenness.ToArray()).IsEquivalentTo(expected.Betweenness.ToArray(), CollectionOrdering.Matching);
    }

    private static async Task AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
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
            await Outcome.AssertSame(() => LegacyRanking.PageRank(directed, options), () => PageRank(directed, options, parallel), AssertSame);
            await Outcome.AssertSame(() => LegacyRanking.PageRank(undirected, options), () => PageRank(undirected, options, parallel), AssertSame);
            await AssertSame(LegacyRanking.CentralityMetrics(directed), Centrality(directed, parallel));
            await AssertSame(LegacyRanking.CentralityMetrics(undirected), Centrality(undirected, parallel));
        }

        await Outcome.AssertSame(() => LegacyRanking.PageRank(directed, options), () => directed.PageRank(options), AssertSame);
        await AssertSame(LegacyRanking.CentralityMetrics(undirected), undirected.CentralityMetrics());
    }
}
