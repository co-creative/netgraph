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

    [Test]
    [Arguments(null)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task Two_dense_groups_are_separated(int? seed)
    {
        var result = TwoSquares().KernighanLinBisection(seed);

        await Assert.That(result.CutWeight).IsEqualTo(1);
        await Assert.That(result.First.Count).IsEqualTo(4);
        await Assert.That(result.First.All(v => v < 4) || result.First.All(v => v >= 4)).IsTrue();
        await Assert.That(result.IsInFirst(3)).IsEqualTo(result.IsInFirst(0));
        await Assert.That(result.IsInFirst(4)).IsNotEqualTo(result.IsInFirst(0));
    }

    [Test]
    public async Task Same_seed_gives_the_same_halves()
    {
        var graph = GraphGenerators.ErdosRenyi(30, 0.2, seed: 9);

        var first = graph.KernighanLinBisection(seed: 5);
        var second = graph.KernighanLinBisection(seed: 5);

        await Assert.That(second.First).IsEquivalentTo(first.First, CollectionOrdering.Matching);
        await Assert.That(second.CutWeight).IsEqualTo(first.CutWeight);
    }

    [Test]
    public async Task Weights_decide_which_edges_to_cut()
    {
        var graph = Graph.CreateUndirected<string, WEdge<string>>(
            [new("a", "b", 10), new("b", "c", 1), new("c", "d", 10), new("d", "a", 1)]);

        var result = graph.KernighanLinBisection(edge => edge.Weight);

        await Assert.That(result.CutWeight).IsEqualTo(2);
        await Assert.That(result.IsInFirst("b")).IsEqualTo(result.IsInFirst("a"));
    }

    [Test]
    public async Task Odd_counts_and_tiny_graphs()
    {
        var three = Graph.CreateUndirected<int>([(1, 2), (2, 3)]);
        var result = three.KernighanLinBisection();
        await Assert.That(result.First.Count).IsEqualTo(2);
        await Assert.That(result.Second).HasSingleItem();
        await Assert.That(result.CutWeight).IsEqualTo(1);

        var empty = Graph.CreateUndirected<int>().KernighanLinBisection();
        await Assert.That(empty.First).IsEmpty();
        await Assert.That(empty.Second).IsEmpty();
    }

    [Test]
    public void Invalid_input_is_rejected()
    {
        var graph = Graph.CreateUndirected<int>([(1, 2)]);

        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<int, Edge<int>>)null!).KernighanLinBisection());
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.KernighanLinBisection((Func<Edge<int>, double>)null!));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.KernighanLinBisection(_ => double.NaN));
        Assert.ThrowsExactly<KeyNotFoundException>(() => graph.KernighanLinBisection().IsInFirst(9));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.ThrowsExactly<OperationCanceledException>(() => graph.KernighanLinBisection(cancellationToken: cancellation.Token));
    }

    [Test]
    public async Task Results_cannot_be_mutated_and_class_vertices_work()
    {
        var nodes = Graph.CreateUndirected<Node>(NodeNameComparer.Instance);
        nodes.AddEdge((new Node("a"), new Node("B")));
        nodes.AddEdge((new Node("c"), new Node("D")));

        var result = nodes.KernighanLinBisection(seed: 1);

        await ReadOnlyAssert.Collection(result.First);
        await ReadOnlyAssert.Collection(result.Second);
        await Assert.That(result.CutWeight).IsEqualTo(0);
        await Assert.That(result.IsInFirst(new Node("b"))).IsEqualTo(result.IsInFirst(new Node("A")));
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 150; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Halves_are_balanced_and_never_beat_the_best_bisection(int seed)
    {
        var graph = ShapeGraphs.Undirected(GraphShape.Create(seed, maxVertices: 10), VertexKinds.Int);

        var result = graph.KernighanLinBisection(edge => edge.Weight, seed);

        var n = graph.VertexCount;
        await Assert.That(result.First.Count).IsEqualTo((n + 1) / 2);
        await Assert.That(result.Second.Count).IsEqualTo(n / 2);
        await Assert.That(result.CutWeight).IsEqualTo(graph.Edges.Where(edge => result.IsInFirst(edge.Source) != result.IsInFirst(edge.Target)).Sum(edge => edge.Weight));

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

        await Assert.That(result.CutWeight >= best).IsTrue();
    }
}
