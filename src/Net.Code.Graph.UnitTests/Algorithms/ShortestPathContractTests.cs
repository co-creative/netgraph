using System.Globalization;

namespace Net.Code.Graph.UnitTests.Algorithms;

/// <summary>Pins the behaviour promised in docs/SHORTEST_PATHS.md.</summary>
public sealed class ShortestPathContractTests
{
    private readonly record struct W(string Source, string Target, double Weight) : IEdge<string>;

    [Test]
    public void Johnson_throws_on_a_negative_cycle()
    {
        var graph = Graph.CreateDirected<string, W>([new("a", "b", 1), new("b", "a", -3)]);

        Assert.ThrowsExactly<InvalidOperationException>(() => graph.Johnson(e => e.Weight));
    }

    [Test]
    public async Task Missing_target_throws_with_target_parameter()
    {
        var graph = Graph.CreateDirected<string, W>([new("a", "b", 1)]);

        var weighted = Assert.ThrowsExactly<ArgumentException>(() => graph.ShortestPath("a", "zz", e => e.Weight));
        var unweighted = Assert.ThrowsExactly<ArgumentException>(() => graph.ShortestPath("a", "zz"));

        await Assert.That(weighted.ParamName).IsEqualTo("target");
        await Assert.That(unweighted.ParamName).IsEqualTo("target");
    }

    [Test]
    public async Task DistanceTo_is_null_for_unknown_and_unreachable_vertices()
    {
        var graph = Graph.CreateDirected<string, W>([new("a", "b", 1), new("c", "a", 1)]);

        var result = graph.Dijkstra("a", e => e.Weight);

        await Assert.That(result.DistanceTo("not-in-graph")).IsNull();
        await Assert.That(result.DistanceTo("c")).IsNull();
        await Assert.That(result.DistanceTo("b")).IsEqualTo(1d);
    }

    [Test]
    public async Task Path_text_is_culture_invariant()
    {
        var graph = Graph.CreateDirected<string, W>([new("a", "b", 2.5)]);
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-BE");
            await Assert.That(graph.ShortestPath("a", "b", e => e.Weight)!.ToString()).IsEqualTo("a -> b (cost 2.5)");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Test]
    public async Task Path_is_cached_on_search_result()
    {
        var result = Search.BreadthFirst(0, n => n < 3 ? [n + 1] : [], n => n == 3);

        await Assert.That(result.Path).IsSameReferenceAs(result.Path);
    }
}
