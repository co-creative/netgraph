using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class CliqueTests
{
    private static UndirectedGraph<string, Edge<string>> Friends() => Graph.CreateUndirected<string>(
    [
        ("Ann", "Bo"), ("Ann", "Cy"), ("Bo", "Cy"), ("Cy", "Di"), ("Bo", "Di"),
        ("Di", "Ed"), ("Ed", "Fay"),
    ]);

    [Test]
    public async Task Maximal_cliques_are_listed_in_a_fixed_order()
    {
        var cliques = Friends().MaximalCliques().Select(clique => string.Join(" ", clique)).ToList();

        await Assert.That(cliques.Order()).IsEquivalentTo(["Ann Bo Cy", "Bo Cy Di", "Di Ed", "Ed Fay"], CollectionOrdering.Matching);
        await Assert.That(Friends().MaximalCliques().Select(clique => string.Join(" ", clique))).IsEquivalentTo(cliques, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Maximum_clique_is_a_largest_clique()
    {
        var clique = Friends().MaximumClique();

        await Assert.That(clique.Count).IsEqualTo(3);
    }

    [Test]
    public async Task Self_loops_and_parallel_edges_are_ignored_and_isolated_vertices_are_cliques()
    {
        var graph = Graph.CreateUndirected<int>([(1, 1), (1, 2), (2, 1), (2, 2)]);
        graph.AddVertex(3);

        var cliques = graph.MaximalCliques().Select(clique => clique.ToArray()).ToList();

        await Assert.That(cliques.Count).IsEqualTo(2);
        await Assert.That(cliques).Contains(clique => clique.SequenceEqual([1, 2]));
        await Assert.That(cliques).Contains(clique => clique.SequenceEqual([3]));
    }

    [Test]
    public async Task Empty_graph_has_no_cliques()
    {
        var graph = Graph.CreateUndirected<int>();

        await Assert.That(graph.MaximalCliques()).IsEmpty();
        await Assert.That(graph.MaximumClique()).IsEmpty();
        await Assert.That(graph.ApproximateMinimumVertexCover()).IsEmpty();
    }

    [Test]
    public async Task Enumeration_is_lazy_and_validates_arguments_at_once()
    {
        IReadOnlyUndirectedGraph<int, Edge<int>> none = null!;
        Assert.ThrowsExactly<ArgumentNullException>(() => none.MaximalCliques());
        Assert.ThrowsExactly<ArgumentNullException>(() => none.MaximumClique());
        Assert.ThrowsExactly<ArgumentNullException>(() => none.ApproximateMinimumVertexCover());

        using var cancellation = new CancellationTokenSource();
        var cliques = GraphGenerators.Complete(30).MaximalCliques(cancellation.Token);
        cancellation.Cancel();
        Assert.ThrowsExactly<OperationCanceledException>(() => cliques.First());
        Assert.ThrowsExactly<OperationCanceledException>(() => GraphGenerators.Complete(5).MaximumClique(cancellation.Token));
    }

    [Test]
    public async Task Graph_changes_after_the_call_do_not_affect_the_sequence()
    {
        var graph = Graph.CreateUndirected<int>([(1, 2)]);
        var cliques = graph.MaximalCliques();
        graph.AddEdge((2, 3));

        await Assert.That(cliques).HasSingleItem();
    }

    [Test]
    public async Task Vertex_cover_takes_both_ends_of_a_greedy_matching()
    {
        var star = Graph.CreateUndirected<string>([("hub", "a"), ("hub", "b"), ("hub", "c")]);
        await Assert.That(star.ApproximateMinimumVertexCover()).IsEquivalentTo(["hub", "a"], CollectionOrdering.Matching);

        var loop = Graph.CreateUndirected<string>([("a", "a"), ("b", "c")]);
        await Assert.That(loop.ApproximateMinimumVertexCover()).IsEquivalentTo(["a", "b", "c"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Results_cannot_be_mutated_through_a_cast()
    {
        await ReadOnlyAssert.Collection(Friends().MaximalCliques().First());
        await ReadOnlyAssert.Collection(Friends().MaximumClique());
        await ReadOnlyAssert.Collection(Friends().ApproximateMinimumVertexCover());
    }

    [Test]
    public async Task Facade_exposes_cliques_and_vertex_cover()
    {
        var cliques = Friends().Algorithms().Cliques();

        await Assert.That(cliques.Maximal().Count()).IsEqualTo(4);
        await Assert.That(cliques.Maximum().Count).IsEqualTo(3);
        await Assert.That(cliques.ApproximateMinimumVertexCover()).IsNotEmpty();
    }

    [Test]
    public async Task Works_with_record_struct_and_class_vertices()
    {
        var cells = Graph.CreateUndirected<Cell>([(new Cell(0, 0), new Cell(0, 1)), (new Cell(0, 1), new Cell(1, 1)), (new Cell(1, 1), new Cell(0, 0))]);
        await Assert.That(cells.MaximumClique().Count).IsEqualTo(3);

        var nodes = Graph.CreateUndirected<Node>(NodeNameComparer.Instance);
        nodes.AddEdge((new Node("a"), new Node("B")));
        nodes.AddEdge((new Node("b"), new Node("C")));
        nodes.AddEdge((new Node("c"), new Node("A")));
        await Assert.That(nodes.MaximumClique().Count).IsEqualTo(3);
    }

    [Test]
    public async Task Moon_Moser_graph_has_three_to_the_k_maximal_cliques()
    {
        // The complement of four disjoint triangles: 3^4 maximal cliques of size 4.
        var graph = Graph.CreateUndirected<int>();
        for (var u = 0; u < 12; u++)
        {
            for (var v = u + 1; v < 12; v++)
            {
                if (u / 3 != v / 3)
                {
                    graph.AddEdge((u, v));
                }
            }
        }

        var cliques = graph.MaximalCliques().ToList();

        await Assert.That(cliques.Count).IsEqualTo(81);
        foreach (var clique in cliques)
        {
            await Assert.That(clique.Count).IsEqualTo(4);
        }
        await Assert.That(cliques.Select(clique => string.Join(",", clique)).Distinct().Count()).IsEqualTo(81);
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 300; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Agrees_with_checking_every_subset(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 11);
        await AssertAgrees(ShapeGraphs.Undirected(shape, VertexKinds.Int), VertexKinds.Int.Comparer);
        await AssertAgrees(ShapeGraphs.Undirected(shape, VertexKinds.Class), VertexKinds.Class.Comparer);
    }

    private static async Task AssertAgrees<TVertex>(UndirectedGraph<TVertex, WEdge<TVertex>> graph, IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
    {
        var vertices = graph.Vertices;
        var n = vertices.Count;
        var index = new Dictionary<TVertex, int>(comparer);
        for (var i = 0; i < n; i++)
        {
            index[vertices[i]] = i;
        }

        var adjacent = new bool[n, n];
        foreach (var edge in graph.Edges)
        {
            adjacent[index[edge.Source], index[edge.Target]] = true;
            adjacent[index[edge.Target], index[edge.Source]] = true;
        }

        bool IsClique(int mask)
        {
            for (var u = 0; u < n; u++)
            {
                for (var v = u + 1; v < n; v++)
                {
                    if ((mask >> u & 1) == 1 && (mask >> v & 1) == 1 && !adjacent[u, v])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        var expected = new List<int>();
        var largest = 0;
        var smallestCover = n;
        for (var mask = 1; mask < 1 << n; mask++)
        {
            if (IsClique(mask))
            {
                largest = Math.Max(largest, int.PopCount(mask));
                if (Enumerable.Range(0, n).All(v => (mask >> v & 1) == 1 || !IsClique(mask | 1 << v)))
                {
                    expected.Add(mask);
                }
            }
        }

        for (var mask = 0; mask < 1 << n; mask++)
        {
            if (graph.Edges.All(edge => (mask >> index[edge.Source] & 1) == 1 || (mask >> index[edge.Target] & 1) == 1))
            {
                smallestCover = Math.Min(smallestCover, int.PopCount(mask));
            }
        }

        var actual = new List<int>();
        foreach (var clique in graph.MaximalCliques())
        {
            await Assert.That(clique.Select(v => index[v])).IsEquivalentTo(clique.Select(v => index[v]).Order(), CollectionOrdering.Matching);
            actual.Add(clique.Aggregate(0, (mask, v) => mask | 1 << index[v]));
        }
        await Assert.That(actual.Order()).IsEquivalentTo(expected.Order(), CollectionOrdering.Matching);
        await Assert.That(graph.MaximumClique().Count).IsEqualTo(largest);
        await Assert.That(IsClique(graph.MaximumClique().Aggregate(0, (mask, v) => mask | 1 << index[v]))).IsTrue();

        var cover = graph.ApproximateMinimumVertexCover().Select(v => index[v]).ToHashSet();
        foreach (var edge in graph.Edges)
        {
            await Assert.That(cover.Contains(index[edge.Source]) || cover.Contains(index[edge.Target])).IsTrue();
        }
        await Assert.That(cover.Count <= 2 * smallestCover).IsTrue();
    }
}
