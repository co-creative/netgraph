namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class AlternativePathTests
{
    private sealed record Road(string Source, string Target, int Weight) : IEdge<string>;

    /// <summary>The example graph of the Wikipedia article on Yen's algorithm.</summary>
    private static DirectedAdjacencyGraph<string, Road> YenExample() => Graph.CreateDirected<string, Road>(
    [
        new("C", "D", 3), new("C", "E", 2), new("D", "F", 4),
        new("E", "D", 1), new("E", "F", 2), new("E", "G", 3),
        new("F", "G", 2), new("F", "H", 1), new("G", "H", 2),
    ]);

    [Fact]
    public void KShortestPaths_finds_the_three_paths_of_the_classic_example()
    {
        var paths = YenExample().KShortestPaths("C", "H", 3, e => e.Weight);

        Assert.Equal(
            ["C -> E -> F -> H (cost 5)", "C -> E -> G -> H (cost 7)", "C -> D -> F -> H (cost 8)"],
            paths.Select(path => path.ToString()));
    }

    [Fact]
    public void KShortestPaths_breaks_ties_in_order_of_discovery()
    {
        var paths = YenExample().KShortestPaths("C", "H", 10, e => e.Weight);

        Assert.Equal(
            [
                "C -> E -> F -> H (cost 5)",
                "C -> E -> G -> H (cost 7)",
                "C -> D -> F -> H (cost 8)",
                "C -> E -> F -> G -> H (cost 8)",
                "C -> E -> D -> F -> H (cost 8)",
                "C -> D -> F -> G -> H (cost 11)",
                "C -> E -> D -> F -> G -> H (cost 11)",
            ],
            paths.Select(path => path.ToString()));
    }

    [Fact]
    public void KShortestPaths_returns_every_simple_path_when_k_is_larger()
    {
        var graph = Graph.CreateDirected<string, Road>([new("A", "B", 1), new("B", "C", 1), new("A", "C", 5), new("C", "A", 1)]);

        var paths = graph.KShortestPaths("A", "C", 100, e => e.Weight);

        Assert.Equal(["A -> B -> C (cost 2)", "A -> C (cost 5)"], paths.Select(path => path.ToString()));
    }

    [Fact]
    public void KShortestPaths_tells_parallel_edges_apart()
    {
        var first = new Road("A", "B", 1);
        var second = new Road("A", "B", 2);
        var graph = Graph.CreateDirected<string, Road>([first, second]);

        var paths = graph.KShortestPaths("A", "B", 5, e => e.Weight);

        Assert.Equal(2, paths.Count);
        Assert.Same(first, Assert.Single(paths[0].Edges));
        Assert.Same(second, Assert.Single(paths[1].Edges));
    }

    [Fact]
    public void KShortestPaths_from_a_vertex_to_itself_is_the_single_empty_path()
    {
        var path = Assert.Single(YenExample().KShortestPaths("C", "C", 4, e => e.Weight));

        Assert.Equal(["C"], path.Vertices);
        Assert.Empty(path.Edges);
        Assert.Equal(0, path.Cost);
    }

    [Fact]
    public void KShortestPaths_is_empty_when_the_target_cannot_be_reached()
    {
        Assert.Empty(YenExample().KShortestPaths("H", "C", 3, e => e.Weight));
        Assert.Empty(YenExample().KShortestPaths("H", "C", 3));
    }

    [Fact]
    public void KShortestPaths_without_weights_counts_edges()
    {
        var paths = YenExample().KShortestPaths("C", "H", 3);

        Assert.Equal([3, 3, 3], paths.Select(path => path.Cost));
        Assert.Equal("C -> D -> F -> H (cost 3)", paths[0].ToString());
    }

    [Fact]
    public void KShortestPaths_works_on_undirected_graphs()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("A", "B", 1), new("C", "B", 1), new("A", "C", 3)]);

        var paths = graph.KShortestPaths("C", "A", 5, e => e.Weight);

        Assert.Equal(["C -> B -> A (cost 2)", "C -> A (cost 3)"], paths.Select(path => path.ToString()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void KShortestPaths_rejects_a_k_that_is_not_positive(int k)
    {
        var graph = YenExample();

        Assert.Equal("k", Assert.Throws<ArgumentOutOfRangeException>(() => graph.KShortestPaths("C", "H", k, e => e.Weight)).ParamName);
        Assert.Equal("k", Assert.Throws<ArgumentOutOfRangeException>(() => graph.KShortestPaths("C", "H", k)).ParamName);
    }

    [Fact]
    public void KShortestPaths_validates_its_arguments()
    {
        var graph = YenExample();

        Assert.Equal("source", Assert.Throws<ArgumentException>(() => graph.KShortestPaths("X", "H", 1, e => e.Weight)).ParamName);
        Assert.Equal("target", Assert.Throws<ArgumentException>(() => graph.KShortestPaths("C", "X", 1, e => e.Weight)).ParamName);
        Assert.Throws<ArgumentNullException>(() => graph.KShortestPaths("C", "H", 1, (Func<Road, int>)null!));
        Assert.Equal("weight", Assert.Throws<ArgumentOutOfRangeException>(() => graph.KShortestPaths("C", "H", 2, e => -e.Weight)).ParamName);
    }

    [Fact]
    public void KShortestPaths_honors_a_cancelled_token()
    {
        var graph = YenExample();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => graph.KShortestPaths("C", "H", 3, e => e.Weight, cancellation.Token));
        Assert.Throws<OperationCanceledException>(() => graph.KShortestPaths("C", "C", 3, cancellation.Token));
    }

    [Fact]
    public void KShortestPaths_calls_the_weight_selector_once_per_edge()
    {
        var graph = YenExample();
        var calls = 0;

        graph.KShortestPaths("C", "H", 10, e =>
        {
            calls++;
            return e.Weight;
        });

        Assert.True(calls <= graph.EdgeCount, $"{calls} calls for {graph.EdgeCount} edges");
    }

    [Fact]
    public void BidirectionalShortestPath_finds_the_cheapest_path()
    {
        var path = YenExample().BidirectionalShortestPath("C", "H", e => e.Weight);

        Assert.NotNull(path);
        Assert.Equal("C -> E -> F -> H (cost 5)", path.ToString());
    }

    [Fact]
    public void BidirectionalShortestPath_follows_edge_direction()
    {
        Assert.Null(YenExample().BidirectionalShortestPath("H", "C", e => e.Weight));
    }

    [Fact]
    public void BidirectionalShortestPath_from_a_vertex_to_itself_is_empty()
    {
        var path = YenExample().BidirectionalShortestPath("E", "E", e => e.Weight);

        Assert.NotNull(path);
        Assert.Equal(["E"], path.Vertices);
        Assert.Equal(0, path.Cost);
    }

    [Fact]
    public void BidirectionalShortestPath_works_on_undirected_graphs()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("A", "B", 1), new("C", "B", 1), new("A", "C", 3)]);

        Assert.Equal("C -> B -> A (cost 2)", graph.BidirectionalShortestPath("C", "A", e => e.Weight)?.ToString());
    }

    [Fact]
    public void BidirectionalShortestPath_never_returns_a_walk_through_zero_weight_cycles()
    {
        var graph = Graph.CreateDirected<string, Road>(
        [
            new("S", "Y", 0), new("Y", "A", 0), new("A", "B", 0), new("B", "Y", 0), new("Y", "T", 1),
        ]);

        var path = graph.BidirectionalShortestPath("S", "T", e => e.Weight);

        Assert.NotNull(path);
        Assert.Equal("S -> Y -> T (cost 1)", path.ToString());
    }

    [Fact]
    public void BidirectionalShortestPath_does_not_overflow_where_dijkstra_does_not()
    {
        var graph = Graph.CreateDirected<string, Road>(
        [
            new("S", "T", 1_500_000_000), new("S", "A", 1_200_000_000), new("B", "T", 1_200_000_000),
        ]);

        Assert.Equal(1_500_000_000, graph.ShortestPath("S", "T", e => e.Weight)?.Cost);
        Assert.Equal(1_500_000_000, graph.BidirectionalShortestPath("S", "T", e => e.Weight)?.Cost);
    }

    [Fact]
    public void BidirectionalShortestPath_validates_its_arguments()
    {
        var graph = YenExample();

        Assert.Equal("source", Assert.Throws<ArgumentException>(() => graph.BidirectionalShortestPath("X", "H", e => e.Weight)).ParamName);
        Assert.Equal("target", Assert.Throws<ArgumentException>(() => graph.BidirectionalShortestPath("C", "X", e => e.Weight)).ParamName);
        Assert.Throws<ArgumentNullException>(() => graph.BidirectionalShortestPath("C", "H", (Func<Road, int>)null!));
        Assert.Equal("weight", Assert.Throws<ArgumentOutOfRangeException>(() => graph.BidirectionalShortestPath("C", "H", e => -e.Weight)).ParamName);
    }

    [Fact]
    public void Facade_exposes_both_algorithms()
    {
        var shortestPaths = YenExample().Algorithms().ShortestPath();

        Assert.Equal(5, shortestPaths.BidirectionalShortestPath("C", "H", e => e.Weight)?.Cost);
        Assert.Equal([5, 7, 8], shortestPaths.KShortestPaths("C", "H", 3, e => e.Weight).Select(path => path.Cost));
        Assert.Equal(3, shortestPaths.KShortestPaths("C", "H", 3).Count);
    }
}
