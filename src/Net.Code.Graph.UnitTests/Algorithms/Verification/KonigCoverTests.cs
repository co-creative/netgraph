using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class KonigCoverTests
{
    [Fact]
    public void Hopcroft_karp_sets_a_minimum_vertex_cover_of_equal_size()
    {
        // Left: l1, l2, l3; right: r1, r2. l1 and l2 both only reach r1, so the matching has two edges.
        var graph = Graph.CreateUndirected<string>([("l1", "r1"), ("l2", "r1"), ("l3", "r1"), ("l3", "r2")]);

        var result = graph.HopcroftKarpMaximumBipartiteMatching(v => v.StartsWith('l'));

        Assert.Equal(2, result.Size);
        Assert.NotNull(result.VertexCover);
        Assert.Equal(["l3", "r1"], result.VertexCover.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_cover_of_an_edgeless_graph_is_empty()
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertex("l");
        graph.AddVertex("r");

        var result = graph.HopcroftKarpMaximumBipartiteMatching(v => v == "l");

        Assert.NotNull(result.VertexCover);
        Assert.Empty(result.VertexCover);
    }

    [Fact]
    public void Greedy_matching_has_no_cover()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);

        Assert.Null(graph.GreedyMaximalMatching().VertexCover);
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 200; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void The_cover_touches_every_edge_and_matches_the_matching_size(int seed)
    {
        var (shape, leftCount) = GraphShape.Bipartite(seed);
        var graph = shape.ToUndirected(VertexKinds.Int);
        bool IsLeft(int vertex) => vertex / 3 < leftCount;
        if (graph.Edges.Any(edge => IsLeft(edge.Source) == IsLeft(edge.Target)))
        {
            return;
        }

        var result = graph.HopcroftKarpMaximumBipartiteMatching(IsLeft);

        Assert.NotNull(result.VertexCover);
        Assert.Equal(result.Size, result.VertexCover.Count);
        var cover = result.VertexCover.ToHashSet();
        Assert.All(graph.Edges, edge => Assert.True(cover.Contains(edge.Source) || cover.Contains(edge.Target)));
    }
}
