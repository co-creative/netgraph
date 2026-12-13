using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class LowestCommonAncestorTests
{
    private static DirectedAdjacencyGraph<string, Edge<string>> Family() => Graph.CreateDirected<string>(
        [("Ada", "Ben"), ("Ada", "Cleo"), ("Ben", "Dan"), ("Ben", "Eve"), ("Cleo", "Fay"), ("Eve", "Gus")]);

    [Fact]
    public void Answers_every_pair_in_a_directed_tree()
    {
        var result = Family().LowestCommonAncestors("Ada", [("Dan", "Gus"), ("Gus", "Fay"), ("Eve", "Gus"), ("Cleo", "Cleo")]);

        Assert.Equal("Ada", result.Root);
        Assert.Equal(4, result.Count);
        Assert.Equal(["Ben", "Ada", "Eve", "Cleo"], Enumerable.Range(0, 4).Select(i => result.TryGetAncestor(i, out var a) ? a : "-"));
        Assert.True(result.TryGetAncestor("Gus", "Dan", out var ancestor));
        Assert.Equal("Ben", ancestor);
        Assert.Equal(("Gus", "Fay"), result.GetPair(1));
    }

    [Fact]
    public void Undirected_tree_is_rooted_at_the_given_vertex()
    {
        var tree = Graph.CreateUndirected<int>([(1, 2), (2, 3), (2, 4), (4, 5)]);

        var fromOne = tree.LowestCommonAncestors(1, [(3, 5)]);
        var fromFive = tree.LowestCommonAncestors(5, [(3, 1), (3, 4)]);

        Assert.True(fromOne.TryGetAncestor(0, out var a) && a == 2);
        Assert.True(fromFive.TryGetAncestor(0, out var b) && b == 2);
        Assert.True(fromFive.TryGetAncestor(1, out var c) && c == 4);
    }

    [Fact]
    public void Vertices_outside_the_tree_have_no_ancestor()
    {
        var graph = Family();
        graph.AddEdge(("Zoe", "Yan"));

        var result = graph.LowestCommonAncestors("Ben", [("Dan", "Fay"), ("Zoe", "Yan"), ("Dan", "Gus")]);

        Assert.False(result.TryGetAncestor(0, out _));
        Assert.False(result.TryGetAncestor(1, out _));
        Assert.True(result.TryGetAncestor(2, out var ancestor));
        Assert.Equal("Ben", ancestor);
        Assert.False(result.TryGetAncestor("Dan", "Ada", out _));
    }

    [Theory]
    [InlineData("Gus", "Ada")]
    [InlineData("Cleo", "Eve")]
    [InlineData("Fay", "Fay")]
    public void Graph_that_is_not_a_tree_below_the_root_throws(string source, string target)
    {
        var graph = Family();
        graph.AddEdge((source, target));

        Assert.Throws<InvalidOperationException>(() => graph.LowestCommonAncestors("Ada", [("Dan", "Fay")]));
    }

    [Fact]
    public void Undirected_cycles_and_parallel_edges_are_not_trees()
    {
        Assert.Throws<InvalidOperationException>(() => Graph.CreateUndirected<int>([(1, 2), (2, 3), (3, 1)]).LowestCommonAncestors(1, []));
        Assert.Throws<InvalidOperationException>(() => Graph.CreateUndirected<int>([(1, 2), (1, 2)]).LowestCommonAncestors(1, []));
    }

    [Fact]
    public void Arguments_are_checked()
    {
        var graph = Family();

        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<string, Edge<string>>)null!).LowestCommonAncestors("Ada", []));
        Assert.Throws<ArgumentException>(() => graph.LowestCommonAncestors("Nobody", []));
        Assert.Throws<ArgumentNullException>(() => graph.LowestCommonAncestors("Ada", null!));
        Assert.Throws<ArgumentException>(() => graph.LowestCommonAncestors("Ada", [("Ada", "Nobody")]));
        var result = graph.LowestCommonAncestors("Ada", [("Ben", "Cleo")]);
        Assert.Throws<ArgumentOutOfRangeException>(() => result.TryGetAncestor(1, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => result.GetPair(-1));
    }

    [Fact]
    public void Deep_trees_do_not_overflow_the_stack()
    {
        const int length = 200_000;
        var path = Graph.CreateDirected<int>([.. Enumerable.Range(0, length - 1).Select(i => new Edge<int>(i, i + 1))]);

        var result = path.LowestCommonAncestors(0, [(length - 1, length / 2)]);

        Assert.True(result.TryGetAncestor(0, out var ancestor));
        Assert.Equal(length / 2, ancestor);
    }

    [Fact]
    public void Facade_and_class_vertices()
    {
        Assert.Equal(1, Family().Algorithms().Structure().LowestCommonAncestors("Ada", [("Dan", "Eve")]).Count);
        Assert.Equal(1, Graph.CreateUndirected<int>([(1, 2)]).Algorithms().Structure().LowestCommonAncestors(1, [(1, 2)]).Count);

        var nodes = Graph.CreateDirected<Node>(NodeNameComparer.Instance);
        nodes.AddEdge((new Node("r"), new Node("A")));
        nodes.AddEdge((new Node("R"), new Node("b")));
        var result = nodes.LowestCommonAncestors(new Node("r"), [(new Node("a"), new Node("B"))]);
        Assert.True(result.TryGetAncestor(new Node("B"), new Node("A"), out var ancestor));
        Assert.Equal("r", ancestor.Name, StringComparer.OrdinalIgnoreCase);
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
    public void Agrees_with_walking_up_the_parents(int seed)
    {
        var random = new Random(seed);
        var n = random.Next(1, 60);
        var parent = new int[n];
        var directed = Graph.CreateDirected<Cell>();
        var undirected = Graph.CreateUndirected<Cell>();
        directed.AddVertex(new Cell(0, 0));
        undirected.AddVertex(new Cell(0, 0));
        foreach (var v in Enumerable.Range(1, n - 1).OrderBy(_ => random.Next()))
        {
            parent[v] = random.Next(v);
        }

        // Edges in a shuffled order, so that the order of the children varies.
        foreach (var v in Enumerable.Range(1, n - 1).OrderBy(_ => random.Next()))
        {
            directed.AddEdge((new Cell(parent[v], 0), new Cell(v, 0)));
            undirected.AddEdge(random.Next(2) == 0 ? (new Cell(parent[v], 0), new Cell(v, 0)) : (new Cell(v, 0), new Cell(parent[v], 0)));
        }

        var pairs = Enumerable.Range(0, 40).Select(_ => (new Cell(random.Next(n), 0), new Cell(random.Next(n), 0))).ToArray();
        var fromDirected = directed.LowestCommonAncestors(new Cell(0, 0), pairs);
        var fromUndirected = undirected.LowestCommonAncestors(new Cell(0, 0), pairs);

        for (var i = 0; i < pairs.Length; i++)
        {
            var expected = Lca(parent, pairs[i].Item1.X, pairs[i].Item2.X);
            Assert.True(fromDirected.TryGetAncestor(i, out var a));
            Assert.True(fromUndirected.TryGetAncestor(i, out var b));
            Assert.Equal(expected, a.X);
            Assert.Equal(expected, b.X);
        }
    }

    private static int Lca(int[] parent, int a, int b)
    {
        var above = new HashSet<int>();
        for (var v = a; ; v = parent[v])
        {
            above.Add(v);
            if (v == 0)
            {
                break;
            }
        }

        var w = b;
        while (!above.Contains(w))
        {
            w = parent[w];
        }

        return w;
    }
}
