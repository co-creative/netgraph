using Net.Code.Graph.Algorithms.Ranking;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class RankingAlgorithmsTests
{
    private readonly record struct VertexId(int Value);

    private readonly record struct StructEdge(VertexId Source, VertexId Target) : IEdge<VertexId>;

    private sealed record VertexNode(string Id);

    private sealed class NodeEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Test]
    public async Task PageRank_returns_stable_scores_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        var graph = Graph.CreateDirected<VertexId, StructEdge>(
        [
            new(v1, v2),
            new(v1, v3),
            new(v1, v4),
            new(v2, v1),
            new(v3, v1),
            new(v4, v1)
        ]);

        var pageRank = graph.PageRank();
        var total = pageRank.Scores.Values.Sum();

        await Assert.That(pageRank.Converged).IsTrue();
        await Assert.That(Math.Round(total, 8)).IsEqualTo(Math.Round(1d, 8));
        await Assert.That(pageRank.GetScore(v1) > pageRank.GetScore(v2)).IsTrue();
        await Assert.That(pageRank.GetScore(v1) > pageRank.GetScore(v3)).IsTrue();
        await Assert.That(pageRank.GetScore(v1) > pageRank.GetScore(v4)).IsTrue();
    }

    [Test]
    public async Task Centrality_metrics_return_expected_shape_for_undirected_path()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4)
        ]);

        var centrality = graph.CentralityMetrics();

        await Assert.That(centrality.GetBetweenness(2) > centrality.GetBetweenness(1)).IsTrue();
        await Assert.That(centrality.GetBetweenness(3) > centrality.GetBetweenness(4)).IsTrue();
        await Assert.That(centrality.GetCloseness(2) > centrality.GetCloseness(1)).IsTrue();
        await Assert.That(centrality.GetCloseness(3) > centrality.GetCloseness(4)).IsTrue();
    }

    [Test]
    public async Task Ranking_algorithms_support_class_vertices_and_edges_through_facades()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var directed = Graph.CreateDirected<VertexNode, NodeEdge>(
        [
            new(a, b),
            new(a, c),
            new(b, d),
            new(c, d),
            new(d, a)
        ]);

        var pageRank = directed.Algorithms().Ranking().PageRank();
        await Assert.That(pageRank.GetScore(a) > pageRank.GetScore(b)).IsTrue();

        var undirected = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(a, b),
            new(b, c),
            new(c, d),
            new(d, a)
        ]);

        var centrality = undirected.Algorithms().Ranking().CentralityMetrics();
        await Assert.That(centrality.GetCloseness(a) > 0d).IsTrue();
        await Assert.That(centrality.GetBetweenness(a) >= 0d).IsTrue();
    }

    [Test]
    [Arguments(double.NaN)]
    [Arguments(-0.1)]
    [Arguments(1.1)]
    public async Task PageRank_rejects_a_damping_factor_outside_zero_to_one(double damping)
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);

        var exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.PageRank(new PageRankOptions<int> { DampingFactor = damping }));
        await Assert.That(exception.ParamName).IsEqualTo("options");
    }

    [Test]
    public async Task PageRank_checks_its_options_on_an_empty_graph_too()
    {
        var graph = Graph.CreateDirected<int>();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.PageRank(new PageRankOptions<int> { DampingFactor = 5 }));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.PageRank(new PageRankOptions<int> { MaxIterations = 0 }));
        await Assert.That(graph.PageRank().Scores).IsEmpty();
    }
}
