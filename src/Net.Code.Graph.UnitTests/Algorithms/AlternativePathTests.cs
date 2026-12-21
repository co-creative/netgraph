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

    [Test]
    public async Task KShortestPaths_finds_the_three_paths_of_the_classic_example()
    {
        var paths = YenExample().KShortestPaths("C", "H", 3, e => e.Weight);

        await Assert.That(paths.Select(path => path.ToString())).IsEquivalentTo(["C -> E -> F -> H (cost 5)", "C -> E -> G -> H (cost 7)", "C -> D -> F -> H (cost 8)"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task KShortestPaths_breaks_ties_in_order_of_discovery()
    {
        var paths = YenExample().KShortestPaths("C", "H", 10, e => e.Weight);

        await Assert.That(paths.Select(path => path.ToString())).IsEquivalentTo([
                "C -> E -> F -> H (cost 5)",
                "C -> E -> G -> H (cost 7)",
                "C -> D -> F -> H (cost 8)",
                "C -> E -> F -> G -> H (cost 8)",
                "C -> E -> D -> F -> H (cost 8)",
                "C -> D -> F -> G -> H (cost 11)",
                "C -> E -> D -> F -> G -> H (cost 11)",
            ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task KShortestPaths_returns_every_simple_path_when_k_is_larger()
    {
        var graph = Graph.CreateDirected<string, Road>([new("A", "B", 1), new("B", "C", 1), new("A", "C", 5), new("C", "A", 1)]);

        var paths = graph.KShortestPaths("A", "C", 100, e => e.Weight);

        await Assert.That(paths.Select(path => path.ToString())).IsEquivalentTo(["A -> B -> C (cost 2)", "A -> C (cost 5)"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task KShortestPaths_tells_parallel_edges_apart()
    {
        var first = new Road("A", "B", 1);
        var second = new Road("A", "B", 2);
        var graph = Graph.CreateDirected<string, Road>([first, second]);

        var paths = graph.KShortestPaths("A", "B", 5, e => e.Weight);

        await Assert.That(paths.Count).IsEqualTo(2);
        await Assert.That((await Assert.That(paths[0].Edges).HasSingleItem())).IsSameReferenceAs(first);
        await Assert.That((await Assert.That(paths[1].Edges).HasSingleItem())).IsSameReferenceAs(second);
    }

    [Test]
    public async Task KShortestPaths_from_a_vertex_to_itself_is_the_single_empty_path()
    {
        var path = await Assert.That(YenExample().KShortestPaths("C", "C", 4, e => e.Weight)).HasSingleItem();

        await Assert.That(path.Vertices).IsEquivalentTo(["C"], CollectionOrdering.Matching);
        await Assert.That(path.Edges).IsEmpty();
        await Assert.That(path.Cost).IsEqualTo(0);
    }

    [Test]
    public async Task KShortestPaths_is_empty_when_the_target_cannot_be_reached()
    {
        await Assert.That(YenExample().KShortestPaths("H", "C", 3, e => e.Weight)).IsEmpty();
        await Assert.That(YenExample().KShortestPaths("H", "C", 3)).IsEmpty();
    }

    [Test]
    public async Task KShortestPaths_without_weights_counts_edges()
    {
        var paths = YenExample().KShortestPaths("C", "H", 3);

        await Assert.That(paths.Select(path => path.Cost)).IsEquivalentTo([3, 3, 3], CollectionOrdering.Matching);
        await Assert.That(paths[0].ToString()).IsEqualTo("C -> D -> F -> H (cost 3)");
    }

    [Test]
    public async Task KShortestPaths_works_on_undirected_graphs()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("A", "B", 1), new("C", "B", 1), new("A", "C", 3)]);

        var paths = graph.KShortestPaths("C", "A", 5, e => e.Weight);

        await Assert.That(paths.Select(path => path.ToString())).IsEquivalentTo(["C -> B -> A (cost 2)", "C -> A (cost 3)"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task KShortestPaths_rejects_a_k_that_is_not_positive(int k)
    {
        var graph = YenExample();

        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.KShortestPaths("C", "H", k, e => e.Weight)).ParamName).IsEqualTo("k");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.KShortestPaths("C", "H", k)).ParamName).IsEqualTo("k");
    }

    [Test]
    public async Task KShortestPaths_validates_its_arguments()
    {
        var graph = YenExample();

        await Assert.That(Assert.ThrowsExactly<ArgumentException>(() => graph.KShortestPaths("X", "H", 1, e => e.Weight)).ParamName).IsEqualTo("source");
        await Assert.That(Assert.ThrowsExactly<ArgumentException>(() => graph.KShortestPaths("C", "X", 1, e => e.Weight)).ParamName).IsEqualTo("target");
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.KShortestPaths("C", "H", 1, (Func<Road, int>)null!));
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.KShortestPaths("C", "H", 2, e => -e.Weight)).ParamName).IsEqualTo("weight");
    }

    [Test]
    public void KShortestPaths_honors_a_cancelled_token()
    {
        var graph = YenExample();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => graph.KShortestPaths("C", "H", 3, e => e.Weight, cancellation.Token));
        Assert.ThrowsExactly<OperationCanceledException>(() => graph.KShortestPaths("C", "C", 3, cancellation.Token));
    }

    [Test]
    public async Task KShortestPaths_calls_the_weight_selector_once_per_edge()
    {
        var graph = YenExample();
        var calls = 0;

        graph.KShortestPaths("C", "H", 10, e =>
        {
            calls++;
            return e.Weight;
        });

        await Assert.That(calls <= graph.EdgeCount).IsTrue().Because($"{calls} calls for {graph.EdgeCount} edges");
    }

    [Test]
    public async Task BidirectionalShortestPath_finds_the_cheapest_path()
    {
        var path = YenExample().BidirectionalShortestPath("C", "H", e => e.Weight);

        await Assert.That(path).IsNotNull();
        await Assert.That(path.ToString()).IsEqualTo("C -> E -> F -> H (cost 5)");
    }

    [Test]
    public async Task BidirectionalShortestPath_follows_edge_direction()
    {
        await Assert.That(YenExample().BidirectionalShortestPath("H", "C", e => e.Weight)).IsNull();
    }

    [Test]
    public async Task BidirectionalShortestPath_from_a_vertex_to_itself_is_empty()
    {
        var path = YenExample().BidirectionalShortestPath("E", "E", e => e.Weight);

        await Assert.That(path).IsNotNull();
        await Assert.That(path.Vertices).IsEquivalentTo(["E"], CollectionOrdering.Matching);
        await Assert.That(path.Cost).IsEqualTo(0);
    }

    [Test]
    public async Task BidirectionalShortestPath_works_on_undirected_graphs()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("A", "B", 1), new("C", "B", 1), new("A", "C", 3)]);

        await Assert.That(graph.BidirectionalShortestPath("C", "A", e => e.Weight)?.ToString()).IsEqualTo("C -> B -> A (cost 2)");
    }

    [Test]
    public async Task BidirectionalShortestPath_never_returns_a_walk_through_zero_weight_cycles()
    {
        var graph = Graph.CreateDirected<string, Road>(
        [
            new("S", "Y", 0), new("Y", "A", 0), new("A", "B", 0), new("B", "Y", 0), new("Y", "T", 1),
        ]);

        var path = graph.BidirectionalShortestPath("S", "T", e => e.Weight);

        await Assert.That(path).IsNotNull();
        await Assert.That(path.ToString()).IsEqualTo("S -> Y -> T (cost 1)");
    }

    [Test]
    public async Task BidirectionalShortestPath_does_not_overflow_where_dijkstra_does_not()
    {
        var graph = Graph.CreateDirected<string, Road>(
        [
            new("S", "T", 1_500_000_000), new("S", "A", 1_200_000_000), new("B", "T", 1_200_000_000),
        ]);

        await Assert.That(graph.ShortestPath("S", "T", e => e.Weight)?.Cost).IsEqualTo(1_500_000_000);
        await Assert.That(graph.BidirectionalShortestPath("S", "T", e => e.Weight)?.Cost).IsEqualTo(1_500_000_000);
    }

    [Test]
    public async Task BidirectionalShortestPath_validates_its_arguments()
    {
        var graph = YenExample();

        await Assert.That(Assert.ThrowsExactly<ArgumentException>(() => graph.BidirectionalShortestPath("X", "H", e => e.Weight)).ParamName).IsEqualTo("source");
        await Assert.That(Assert.ThrowsExactly<ArgumentException>(() => graph.BidirectionalShortestPath("C", "X", e => e.Weight)).ParamName).IsEqualTo("target");
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.BidirectionalShortestPath("C", "H", (Func<Road, int>)null!));
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.BidirectionalShortestPath("C", "H", e => -e.Weight)).ParamName).IsEqualTo("weight");
    }

    [Test]
    public async Task Facade_exposes_both_algorithms()
    {
        var shortestPaths = YenExample().Algorithms().ShortestPath();

        await Assert.That(shortestPaths.BidirectionalShortestPath("C", "H", e => e.Weight)?.Cost).IsEqualTo(5);
        await Assert.That(shortestPaths.KShortestPaths("C", "H", 3, e => e.Weight).Select(path => path.Cost)).IsEquivalentTo([5, 7, 8], CollectionOrdering.Matching);
        await Assert.That(shortestPaths.KShortestPaths("C", "H", 3).Count).IsEqualTo(3);
    }
}
