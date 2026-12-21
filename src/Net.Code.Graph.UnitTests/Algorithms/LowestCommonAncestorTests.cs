using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class LowestCommonAncestorTests
{
    private static DirectedAdjacencyGraph<string, Edge<string>> Family() => Graph.CreateDirected<string>(
        [("Ada", "Ben"), ("Ada", "Cleo"), ("Ben", "Dan"), ("Ben", "Eve"), ("Cleo", "Fay"), ("Eve", "Gus")]);

    [Test]
    public async Task Answers_every_pair_in_a_directed_tree()
    {
        var result = Family().LowestCommonAncestors("Ada", [("Dan", "Gus"), ("Gus", "Fay"), ("Eve", "Gus"), ("Cleo", "Cleo")]);

        await Assert.That(result.Root).IsEqualTo("Ada");
        await Assert.That(result.Count).IsEqualTo(4);
        await Assert.That(Enumerable.Range(0, 4).Select(i => result.TryGetAncestor(i, out var a) ? a : "-")).IsEquivalentTo(["Ben", "Ada", "Eve", "Cleo"], CollectionOrdering.Matching);
        await Assert.That(result.TryGetAncestor("Gus", "Dan", out var ancestor)).IsTrue();
        await Assert.That(ancestor).IsEqualTo("Ben");
        await Assert.That(result.GetPair(1)).IsEqualTo(("Gus", "Fay"));
    }

    [Test]
    public async Task Undirected_tree_is_rooted_at_the_given_vertex()
    {
        var tree = Graph.CreateUndirected<int>([(1, 2), (2, 3), (2, 4), (4, 5)]);

        var fromOne = tree.LowestCommonAncestors(1, [(3, 5)]);
        var fromFive = tree.LowestCommonAncestors(5, [(3, 1), (3, 4)]);

        await Assert.That(fromOne.TryGetAncestor(0, out var a) && a == 2).IsTrue();
        await Assert.That(fromFive.TryGetAncestor(0, out var b) && b == 2).IsTrue();
        await Assert.That(fromFive.TryGetAncestor(1, out var c) && c == 4).IsTrue();
    }

    [Test]
    public async Task Vertices_outside_the_tree_have_no_ancestor()
    {
        var graph = Family();
        graph.AddEdge(("Zoe", "Yan"));

        var result = graph.LowestCommonAncestors("Ben", [("Dan", "Fay"), ("Zoe", "Yan"), ("Dan", "Gus")]);

        await Assert.That(result.TryGetAncestor(0, out _)).IsFalse();
        await Assert.That(result.TryGetAncestor(1, out _)).IsFalse();
        await Assert.That(result.TryGetAncestor(2, out var ancestor)).IsTrue();
        await Assert.That(ancestor).IsEqualTo("Ben");
        await Assert.That(result.TryGetAncestor("Dan", "Ada", out _)).IsFalse();
    }

    [Test]
    [Arguments("Gus", "Ada")]
    [Arguments("Cleo", "Eve")]
    [Arguments("Fay", "Fay")]
    public void Graph_that_is_not_a_tree_below_the_root_throws(string source, string target)
    {
        var graph = Family();
        graph.AddEdge((source, target));

        Assert.ThrowsExactly<InvalidOperationException>(() => graph.LowestCommonAncestors("Ada", [("Dan", "Fay")]));
    }

    [Test]
    public void Undirected_cycles_and_parallel_edges_are_not_trees()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Graph.CreateUndirected<int>([(1, 2), (2, 3), (3, 1)]).LowestCommonAncestors(1, []));
        Assert.ThrowsExactly<InvalidOperationException>(() => Graph.CreateUndirected<int>([(1, 2), (1, 2)]).LowestCommonAncestors(1, []));
    }

    [Test]
    public void Arguments_are_checked()
    {
        var graph = Family();

        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<string, Edge<string>>)null!).LowestCommonAncestors("Ada", []));
        Assert.ThrowsExactly<ArgumentException>(() => graph.LowestCommonAncestors("Nobody", []));
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.LowestCommonAncestors("Ada", null!));
        Assert.ThrowsExactly<ArgumentException>(() => graph.LowestCommonAncestors("Ada", [("Ada", "Nobody")]));
        var result = graph.LowestCommonAncestors("Ada", [("Ben", "Cleo")]);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => result.TryGetAncestor(1, out _));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => result.GetPair(-1));
    }

    [Test]
    public async Task Deep_trees_do_not_overflow_the_stack()
    {
        const int length = 200_000;
        var path = Graph.CreateDirected<int>([.. Enumerable.Range(0, length - 1).Select(i => new Edge<int>(i, i + 1))]);

        var result = path.LowestCommonAncestors(0, [(length - 1, length / 2)]);

        await Assert.That(result.TryGetAncestor(0, out var ancestor)).IsTrue();
        await Assert.That(ancestor).IsEqualTo(length / 2);
    }

    [Test]
    public async Task Facade_and_class_vertices()
    {
        await Assert.That(Family().Algorithms().Structure().LowestCommonAncestors("Ada", [("Dan", "Eve")]).Count).IsEqualTo(1);
        await Assert.That(Graph.CreateUndirected<int>([(1, 2)]).Algorithms().Structure().LowestCommonAncestors(1, [(1, 2)]).Count).IsEqualTo(1);

        var nodes = Graph.CreateDirected<Node>(NodeNameComparer.Instance);
        nodes.AddEdge((new Node("r"), new Node("A")));
        nodes.AddEdge((new Node("R"), new Node("b")));
        var result = nodes.LowestCommonAncestors(new Node("r"), [(new Node("a"), new Node("B"))]);
        await Assert.That(result.TryGetAncestor(new Node("B"), new Node("A"), out var ancestor)).IsTrue();
        await Assert.That(ancestor.Name).IsEqualTo("r", StringComparer.OrdinalIgnoreCase);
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
    public async Task Agrees_with_walking_up_the_parents(int seed)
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
            await Assert.That(fromDirected.TryGetAncestor(i, out var a)).IsTrue();
            await Assert.That(fromUndirected.TryGetAncestor(i, out var b)).IsTrue();
            await Assert.That(a.X).IsEqualTo(expected);
            await Assert.That(b.X).IsEqualTo(expected);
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
