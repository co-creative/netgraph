using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class KernighanLinTests
{
    private static UndirectedGraph<int, Edge<int>> TwoSquares()
    {
        // Two dense groups of four, joined by one edge; the insertion order mixes them.
        var graph = Graph.CreateUndirected<int>();
        foreach (var v in new[] { 0, 4, 1, 5, 2, 6, 3, 7 })
        {
            graph.AddVertex(v);
        }

        foreach (var group in new[] { 0, 4 })
        {
            for (var u = group; u < group + 4; u++)
            {
                for (var v = u + 1; v < group + 4; v++)
                {
                    graph.AddEdge((u, v));
                }
            }
        }

        graph.AddEdge((3, 4));
        return graph;
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Two_dense_groups_are_separated(int? seed)
    {
        var result = TwoSquares().KernighanLinBisection(seed);

        Assert.Equal(1, result.CutWeight);
        Assert.Equal(4, result.First.Count);
        Assert.True(result.First.All(v => v < 4) || result.First.All(v => v >= 4));
        Assert.Equal(result.IsInFirst(0), result.IsInFirst(3));
        Assert.NotEqual(result.IsInFirst(0), result.IsInFirst(4));
    }

    [Fact]
    public void Same_seed_gives_the_same_halves()
    {
        var graph = GraphGenerators.ErdosRenyi(30, 0.2, seed: 9);

        var first = graph.KernighanLinBisection(seed: 5);
        var second = graph.KernighanLinBisection(seed: 5);

        Assert.Equal(first.First, second.First);
        Assert.Equal(first.CutWeight, second.CutWeight);
    }

    [Fact]
    public void Weights_decide_which_edges_to_cut()
    {
        var graph = Graph.CreateUndirected<string, WEdge<string>>(
            [new("a", "b", 10), new("b", "c", 1), new("c", "d", 10), new("d", "a", 1)]);

        var result = graph.KernighanLinBisection(edge => edge.Weight);

        Assert.Equal(2, result.CutWeight);
        Assert.Equal(result.IsInFirst("a"), result.IsInFirst("b"));
    }

    [Fact]
    public void Odd_counts_and_tiny_graphs()
    {
        var three = Graph.CreateUndirected<int>([(1, 2), (2, 3)]);
        var result = three.KernighanLinBisection();
        Assert.Equal(2, result.First.Count);
        Assert.Single(result.Second);
        Assert.Equal(1, result.CutWeight);

        var empty = Graph.CreateUndirected<int>().KernighanLinBisection();
        Assert.Empty(empty.First);
        Assert.Empty(empty.Second);
    }

    [Fact]
    public void Invalid_input_is_rejected()
    {
        var graph = Graph.CreateUndirected<int>([(1, 2)]);

        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<int, Edge<int>>)null!).KernighanLinBisection());
        Assert.Throws<ArgumentNullException>(() => graph.KernighanLinBisection((Func<Edge<int>, double>)null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.KernighanLinBisection(_ => double.NaN));
        Assert.Throws<KeyNotFoundException>(() => graph.KernighanLinBisection().IsInFirst(9));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => graph.KernighanLinBisection(cancellationToken: cancellation.Token));
    }

    [Fact]
    public void Results_cannot_be_mutated_and_class_vertices_work()
    {
        var nodes = Graph.CreateUndirected<Node>(NodeNameComparer.Instance);
        nodes.AddEdge((new Node("a"), new Node("B")));
        nodes.AddEdge((new Node("c"), new Node("D")));

        var result = nodes.KernighanLinBisection(seed: 1);

        ReadOnlyAssert.Collection(result.First);
        ReadOnlyAssert.Collection(result.Second);
        Assert.Equal(0, result.CutWeight);
        Assert.Equal(result.IsInFirst(new Node("A")), result.IsInFirst(new Node("b")));
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 150; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Halves_are_balanced_and_never_beat_the_best_bisection(int seed)
    {
        var graph = ShapeGraphs.Undirected(GraphShape.Create(seed, maxVertices: 10), VertexKinds.Int);

        var result = graph.KernighanLinBisection(edge => edge.Weight, seed);

        var n = graph.VertexCount;
        Assert.Equal((n + 1) / 2, result.First.Count);
        Assert.Equal(n / 2, result.Second.Count);
        Assert.Equal(
            graph.Edges.Where(edge => result.IsInFirst(edge.Source) != result.IsInFirst(edge.Target)).Sum(edge => edge.Weight),
            result.CutWeight);

        var vertices = graph.Vertices;
        var best = double.PositiveInfinity;
        for (var mask = 0; mask < 1 << n; mask++)
        {
            if (int.PopCount(mask) == (n + 1) / 2)
            {
                var index = vertices.Select((v, i) => (v, i)).ToDictionary(p => p.v, p => p.i);
                best = Math.Min(best, graph.Edges.Where(e => (mask >> index[e.Source] & 1) != (mask >> index[e.Target] & 1)).Sum(e => (double)e.Weight));
            }
        }

        Assert.True(result.CutWeight >= best);
    }
}
