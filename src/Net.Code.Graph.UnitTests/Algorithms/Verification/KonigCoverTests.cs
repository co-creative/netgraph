using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class KonigCoverTests
{
    [Test]
    public async Task Hopcroft_karp_sets_a_minimum_vertex_cover_of_equal_size()
    {
        // Left: l1, l2, l3; right: r1, r2. l1 and l2 both only reach r1, so the matching has two edges.
        var graph = Graph.CreateUndirected<string>([("l1", "r1"), ("l2", "r1"), ("l3", "r1"), ("l3", "r2")]);

        var result = graph.HopcroftKarpMaximumBipartiteMatching(v => v.StartsWith('l'));

        await Assert.That(result.Size).IsEqualTo(2);
        await Assert.That(result.VertexCover).IsNotNull();
        await Assert.That(result.VertexCover.Order(StringComparer.Ordinal)).IsEquivalentTo(["l3", "r1"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task The_cover_of_an_edgeless_graph_is_empty()
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertex("l");
        graph.AddVertex("r");

        var result = graph.HopcroftKarpMaximumBipartiteMatching(v => v == "l");

        await Assert.That(result.VertexCover).IsNotNull();
        await Assert.That(result.VertexCover).IsEmpty();
    }

    [Test]
    public async Task Greedy_matching_has_no_cover()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);

        await Assert.That(graph.GreedyMaximalMatching().VertexCover).IsNull();
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 200; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task The_cover_touches_every_edge_and_matches_the_matching_size(int seed)
    {
        var (shape, leftCount) = GraphShape.Bipartite(seed);
        var graph = shape.ToUndirected(VertexKinds.Int);
        bool IsLeft(int vertex) => vertex / 3 < leftCount;
        if (graph.Edges.Any(edge => IsLeft(edge.Source) == IsLeft(edge.Target)))
        {
            return;
        }

        var result = graph.HopcroftKarpMaximumBipartiteMatching(IsLeft);

        await Assert.That(result.VertexCover).IsNotNull();
        await Assert.That(result.VertexCover.Count).IsEqualTo(result.Size);
        var cover = result.VertexCover.ToHashSet();
        foreach (var edge in graph.Edges)
        {
            await Assert.That(cover.Contains(edge.Source) || cover.Contains(edge.Target)).IsTrue();
        }
    }
}
