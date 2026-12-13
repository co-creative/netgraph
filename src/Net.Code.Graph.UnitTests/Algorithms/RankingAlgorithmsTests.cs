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

    [Fact]
    public void PageRank_returns_stable_scores_for_record_struct_models()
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

        Assert.True(pageRank.Converged);
        Assert.Equal(1d, total, 8);
        Assert.True(pageRank.GetScore(v1) > pageRank.GetScore(v2));
        Assert.True(pageRank.GetScore(v1) > pageRank.GetScore(v3));
        Assert.True(pageRank.GetScore(v1) > pageRank.GetScore(v4));
    }

    [Fact]
    public void Centrality_metrics_return_expected_shape_for_undirected_path()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4)
        ]);

        var centrality = graph.CentralityMetrics();

        Assert.True(centrality.GetBetweenness(2) > centrality.GetBetweenness(1));
        Assert.True(centrality.GetBetweenness(3) > centrality.GetBetweenness(4));
        Assert.True(centrality.GetCloseness(2) > centrality.GetCloseness(1));
        Assert.True(centrality.GetCloseness(3) > centrality.GetCloseness(4));
    }

    [Fact]
    public void Ranking_algorithms_support_class_vertices_and_edges_through_facades()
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
        Assert.True(pageRank.GetScore(a) > pageRank.GetScore(b));

        var undirected = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(a, b),
            new(b, c),
            new(c, d),
            new(d, a)
        ]);

        var centrality = undirected.Algorithms().Ranking().CentralityMetrics();
        Assert.True(centrality.GetCloseness(a) > 0d);
        Assert.True(centrality.GetBetweenness(a) >= 0d);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void PageRank_rejects_a_damping_factor_outside_zero_to_one(double damping)
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => graph.PageRank(new PageRankOptions<int> { DampingFactor = damping }));
        Assert.Equal("options", exception.ParamName);
    }

    [Fact]
    public void PageRank_checks_its_options_on_an_empty_graph_too()
    {
        var graph = Graph.CreateDirected<int>();

        Assert.Throws<ArgumentOutOfRangeException>(() => graph.PageRank(new PageRankOptions<int> { DampingFactor = 5 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.PageRank(new PageRankOptions<int> { MaxIterations = 0 }));
        Assert.Empty(graph.PageRank().Scores);
    }
}
