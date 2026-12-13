using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class CliqueTests
{
    private static UndirectedGraph<string, Edge<string>> Friends() => Graph.CreateUndirected<string>(
    [
        ("Ann", "Bo"), ("Ann", "Cy"), ("Bo", "Cy"), ("Cy", "Di"), ("Bo", "Di"),
        ("Di", "Ed"), ("Ed", "Fay"),
    ]);

    [Fact]
    public void Maximal_cliques_are_listed_in_a_fixed_order()
    {
        var cliques = Friends().MaximalCliques().Select(clique => string.Join(" ", clique)).ToList();

        Assert.Equal(["Ann Bo Cy", "Bo Cy Di", "Di Ed", "Ed Fay"], cliques.Order());
        Assert.Equal(cliques, Friends().MaximalCliques().Select(clique => string.Join(" ", clique)));
    }

    [Fact]
    public void Maximum_clique_is_a_largest_clique()
    {
        var clique = Friends().MaximumClique();

        Assert.Equal(3, clique.Count);
    }

    [Fact]
    public void Self_loops_and_parallel_edges_are_ignored_and_isolated_vertices_are_cliques()
    {
        var graph = Graph.CreateUndirected<int>([(1, 1), (1, 2), (2, 1), (2, 2)]);
        graph.AddVertex(3);

        var cliques = graph.MaximalCliques().Select(clique => clique.ToArray()).ToList();

        Assert.Equal(2, cliques.Count);
        Assert.Contains(cliques, clique => clique.SequenceEqual([1, 2]));
        Assert.Contains(cliques, clique => clique.SequenceEqual([3]));
    }

    [Fact]
    public void Empty_graph_has_no_cliques()
    {
        var graph = Graph.CreateUndirected<int>();

        Assert.Empty(graph.MaximalCliques());
        Assert.Empty(graph.MaximumClique());
        Assert.Empty(graph.ApproximateMinimumVertexCover());
    }

    [Fact]
    public void Enumeration_is_lazy_and_validates_arguments_at_once()
    {
        IReadOnlyUndirectedGraph<int, Edge<int>> none = null!;
        Assert.Throws<ArgumentNullException>(() => none.MaximalCliques());
        Assert.Throws<ArgumentNullException>(() => none.MaximumClique());
        Assert.Throws<ArgumentNullException>(() => none.ApproximateMinimumVertexCover());

        using var cancellation = new CancellationTokenSource();
        var cliques = GraphGenerators.Complete(30).MaximalCliques(cancellation.Token);
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => cliques.First());
        Assert.Throws<OperationCanceledException>(() => GraphGenerators.Complete(5).MaximumClique(cancellation.Token));
    }

    [Fact]
    public void Graph_changes_after_the_call_do_not_affect_the_sequence()
    {
        var graph = Graph.CreateUndirected<int>([(1, 2)]);
        var cliques = graph.MaximalCliques();
        graph.AddEdge((2, 3));

        Assert.Single(cliques);
    }

    [Fact]
    public void Vertex_cover_takes_both_ends_of_a_greedy_matching()
    {
        var star = Graph.CreateUndirected<string>([("hub", "a"), ("hub", "b"), ("hub", "c")]);
        Assert.Equal(["hub", "a"], star.ApproximateMinimumVertexCover());

        var loop = Graph.CreateUndirected<string>([("a", "a"), ("b", "c")]);
        Assert.Equal(["a", "b", "c"], loop.ApproximateMinimumVertexCover());
    }

    [Fact]
    public void Results_cannot_be_mutated_through_a_cast()
    {
        ReadOnlyAssert.Collection(Friends().MaximalCliques().First());
        ReadOnlyAssert.Collection(Friends().MaximumClique());
        ReadOnlyAssert.Collection(Friends().ApproximateMinimumVertexCover());
    }

    [Fact]
    public void Facade_exposes_cliques_and_vertex_cover()
    {
        var cliques = Friends().Algorithms().Cliques();

        Assert.Equal(4, cliques.Maximal().Count());
        Assert.Equal(3, cliques.Maximum().Count);
        Assert.NotEmpty(cliques.ApproximateMinimumVertexCover());
    }

    [Fact]
    public void Works_with_record_struct_and_class_vertices()
    {
        var cells = Graph.CreateUndirected<Cell>([(new Cell(0, 0), new Cell(0, 1)), (new Cell(0, 1), new Cell(1, 1)), (new Cell(1, 1), new Cell(0, 0))]);
        Assert.Equal(3, cells.MaximumClique().Count);

        var nodes = Graph.CreateUndirected<Node>(NodeNameComparer.Instance);
        nodes.AddEdge((new Node("a"), new Node("B")));
        nodes.AddEdge((new Node("b"), new Node("C")));
        nodes.AddEdge((new Node("c"), new Node("A")));
        Assert.Equal(3, nodes.MaximumClique().Count);
    }

    [Fact]
    public void Moon_Moser_graph_has_three_to_the_k_maximal_cliques()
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

        Assert.Equal(81, cliques.Count);
        Assert.All(cliques, clique => Assert.Equal(4, clique.Count));
        Assert.Equal(81, cliques.Select(clique => string.Join(",", clique)).Distinct().Count());
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 300; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Agrees_with_checking_every_subset(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 11);
        AssertAgrees(ShapeGraphs.Undirected(shape, VertexKinds.Int), VertexKinds.Int.Comparer);
        AssertAgrees(ShapeGraphs.Undirected(shape, VertexKinds.Class), VertexKinds.Class.Comparer);
    }

    private static void AssertAgrees<TVertex>(UndirectedGraph<TVertex, WEdge<TVertex>> graph, IEqualityComparer<TVertex> comparer)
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

        var actual = graph.MaximalCliques()
            .Select(clique =>
            {
                Assert.Equal(clique.Select(v => index[v]).Order(), clique.Select(v => index[v]));
                return clique.Aggregate(0, (mask, v) => mask | 1 << index[v]);
            })
            .ToList();
        Assert.Equal(expected.Order(), actual.Order());
        Assert.Equal(largest, graph.MaximumClique().Count);
        Assert.True(IsClique(graph.MaximumClique().Aggregate(0, (mask, v) => mask | 1 << index[v])));

        var cover = graph.ApproximateMinimumVertexCover().Select(v => index[v]).ToHashSet();
        Assert.All(graph.Edges, edge => Assert.True(cover.Contains(index[edge.Source]) || cover.Contains(index[edge.Target])));
        Assert.True(cover.Count <= 2 * smallestCover);
    }
}
