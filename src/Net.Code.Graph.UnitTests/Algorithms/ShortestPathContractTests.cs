using System.Globalization;
using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.UnitTests.Algorithms;

/// <summary>Pins the behaviour promised in docs/SHORTEST_PATHS.md.</summary>
public sealed class ShortestPathContractTests
{
    private readonly record struct W(string Source, string Target, double Weight) : IEdge<string>;

    [Fact]
    public void Johnson_throws_on_a_negative_cycle()
    {
        var graph = Graph.CreateDirected<string, W>([new("a", "b", 1), new("b", "a", -3)]);

        Assert.Throws<InvalidOperationException>(() => graph.Johnson(e => e.Weight));
    }

    [Fact]
    public void Missing_target_throws_with_target_parameter()
    {
        var graph = Graph.CreateDirected<string, W>([new("a", "b", 1)]);

        var weighted = Assert.Throws<ArgumentException>(() => graph.ShortestPath("a", "zz", e => e.Weight));
        var unweighted = Assert.Throws<ArgumentException>(() => graph.ShortestPath("a", "zz"));

        Assert.Equal("target", weighted.ParamName);
        Assert.Equal("target", unweighted.ParamName);
    }

    [Fact]
    public void DistanceTo_is_null_for_unknown_and_unreachable_vertices()
    {
        var graph = Graph.CreateDirected<string, W>([new("a", "b", 1), new("c", "a", 1)]);

        var result = graph.Dijkstra("a", e => e.Weight);

        Assert.Null(result.DistanceTo("not-in-graph"));
        Assert.Null(result.DistanceTo("c"));
        Assert.Equal(1d, result.DistanceTo("b"));
    }

    [Fact]
    public void Path_text_is_culture_invariant()
    {
        var graph = Graph.CreateDirected<string, W>([new("a", "b", 2.5)]);
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-BE");
            Assert.Equal("a -> b (cost 2.5)", graph.ShortestPath("a", "b", e => e.Weight)!.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Path_is_cached_on_search_result()
    {
        var result = Search.BreadthFirst(0, n => n < 3 ? [n + 1] : [], n => n == 3);

        Assert.Same(result.Path, result.Path);
    }
}
