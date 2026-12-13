using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class TransitiveClosureAndReductionTests
{
    private sealed record Dependency(string Source, string Target, string Label) : IEdge<string>;

    [Fact]
    public void Closure_adds_an_edge_for_every_vertex_reachable_by_a_path()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "d")]);
        graph.AddVertex("e");

        var closure = graph.TransitiveClosure();

        Assert.Equal(["a", "b", "c", "d", "e"], closure.Vertices);
        Assert.Equal(
            ["a b", "a c", "a d", "b c", "b d", "c d"],
            closure.Edges.Select(edge => $"{edge.Source} {edge.Target}"));
    }

    [Fact]
    public void Closure_keeps_existing_edges_and_creates_the_others_with_the_factory()
    {
        var existing = new Dependency("a", "b", "declared");
        var graph = Graph.CreateDirected<string, Dependency>([existing, new("b", "c", "declared"), new("a", "b", "duplicate")]);

        var closure = graph.TransitiveClosure((source, target) => new Dependency(source, target, "implied"));

        Assert.Equal(3, closure.EdgeCount);
        Assert.Same(existing, closure.Edges[0]);
        Assert.Equal(new Dependency("a", "c", "implied"), closure.Edges[1]);
        Assert.Equal("declared", closure.Edges[2].Label);
    }

    [Fact]
    public void Closure_gives_vertices_on_a_cycle_a_self_loop()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3), (4, 4)]);

        var closure = graph.TransitiveClosure();

        Assert.Equal(
            [(1, 1), (1, 2), (1, 3), (2, 1), (2, 2), (2, 3), (4, 4)],
            closure.Edges.Select(edge => (edge.Source, edge.Target)));
    }

    [Fact]
    public void Closure_keeps_the_vertex_comparer()
    {
        var graph = Graph.CreateDirected<string>(StringComparer.OrdinalIgnoreCase);
        graph.AddEdge(("a", "B"));
        graph.AddEdge(("b", "c"));

        var closure = graph.TransitiveClosure();

        Assert.Same(StringComparer.OrdinalIgnoreCase, closure.VertexComparer);
        Assert.Equal(3, closure.EdgeCount);
        Assert.Contains(closure.Edges, edge => edge is { Source: "a", Target: "c" });
    }

    [Fact]
    public void Reduction_removes_edges_implied_by_longer_paths()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c"), ("c", "d"), ("a", "d"), ("b", "d")]);

        var reduction = graph.TransitiveReduction();

        Assert.Equal(graph.Vertices, reduction.Vertices);
        Assert.Equal(["a b", "b c", "c d"], reduction.Edges.Select(edge => $"{edge.Source} {edge.Target}"));
    }

    [Fact]
    public void Reduction_keeps_the_first_of_parallel_edges_and_the_original_edge_objects()
    {
        var first = new Dependency("a", "b", "first");
        var graph = Graph.CreateDirected<string, Dependency>([first, new("a", "b", "second"), new("b", "c", "x")]);
        graph.AddVertex("z");

        var reduction = graph.TransitiveReduction();

        Assert.Equal(2, reduction.EdgeCount);
        Assert.Same(first, reduction.Edges[0]);
        Assert.Contains("z", reduction.Vertices);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Reduction_of_a_cyclic_graph_throws(bool selfLoop)
    {
        var graph = selfLoop
            ? Graph.CreateDirected<int>([(1, 2), (2, 2)])
            : Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1)]);

        Assert.Throws<InvalidOperationException>(() => graph.TransitiveReduction());
    }

    [Fact]
    public void Reduction_of_the_condensation_handles_cyclic_graphs()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3), (1, 3), (3, 4), (1, 4)]);

        var reduction = graph.Condensation().Graph.TransitiveReduction();

        Assert.Equal([(0, 1), (1, 2)], reduction.Edges.Select(edge => (edge.Source, edge.Target)));
    }

    [Fact]
    public void Empty_graph_gives_empty_results()
    {
        var graph = Graph.CreateDirected<int>();

        Assert.Equal(0, graph.TransitiveClosure().VertexCount);
        Assert.Equal(0, graph.TransitiveReduction().VertexCount);
    }

    [Fact]
    public void Arguments_are_checked()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);
        IReadOnlyDirectedGraph<int, Edge<int>> none = null!;

        Assert.Throws<ArgumentNullException>(() => none.TransitiveClosure());
        Assert.Throws<ArgumentNullException>(() => none.TransitiveClosure((s, t) => new Edge<int>(s, t)));
        Assert.Throws<ArgumentNullException>(() => graph.TransitiveClosure((Func<int, int, Edge<int>>)null!));
        Assert.Throws<ArgumentNullException>(() => none.TransitiveReduction());
    }

    [Fact]
    public void A_cancelled_token_stops_both()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => graph.TransitiveClosure(cancellation.Token));
        Assert.Throws<OperationCanceledException>(() => graph.TransitiveReduction(cancellation.Token));
    }

    [Fact]
    public void Long_paths_do_not_overflow_the_stack()
    {
        const int length = 2_000;
        var path = Graph.CreateDirected<int>([.. Enumerable.Range(0, length - 1).Select(i => new Edge<int>(i, i + 1))]);
        path.AddEdge((0, length - 1));

        Assert.Equal(length - 1, path.TransitiveReduction().EdgeCount);
        Assert.Equal(length * (length - 1) / 2, path.TransitiveClosure().EdgeCount);
    }

    [Fact]
    public void Facade_exposes_closure_and_reduction()
    {
        var structure = Graph.CreateDirected<int>([(1, 2), (2, 3), (1, 3)]).Algorithms().Structure();

        Assert.Equal(3, structure.TransitiveClosure().EdgeCount);
        Assert.Equal(3, structure.TransitiveClosure((s, t) => new Edge<int>(s, t)).EdgeCount);
        Assert.Equal(2, structure.TransitiveReduction().EdgeCount);
    }

    public static TheoryData<int> Seeds() => DifferentialTests.SeedData();

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Closure_agrees_with_reachability(int seed)
    {
        AssertClosure(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Int));
        AssertClosure(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.String));
        AssertClosure(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Struct));
        AssertClosure(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Class));
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Reduction_agrees_with_reachability(int seed)
    {
        AssertReduction(Acyclic(GraphShape.Create(seed), VertexKinds.Int));
        AssertReduction(Acyclic(GraphShape.Create(seed), VertexKinds.String));
        AssertReduction(Acyclic(GraphShape.Create(seed), VertexKinds.Struct));
        AssertReduction(Acyclic(GraphShape.Create(seed), VertexKinds.Class));
    }

    /// <summary>The shape with every edge pointing from the lower to the higher id and self-loops left out.</summary>
    private static DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> Acyclic<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
        where TVertex : notnull =>
        ShapeGraphs.Directed(
            shape with
            {
                Edges = [.. shape.Edges
                    .Where(edge => edge.Source != edge.Target)
                    .Select(edge => (Math.Min(edge.Source, edge.Target), Math.Max(edge.Source, edge.Target), edge.Weight))],
            },
            kind);

    private static void AssertClosure<TVertex>(DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph)
        where TVertex : notnull
    {
        var vertices = graph.Vertices;
        var reach = ShapeGraphs.Reachability(graph);
        var closure = graph.TransitiveClosure((source, target) => new WEdge<TVertex>(source, target, -1));

        Assert.Equal(vertices, closure.Vertices);
        var expected = new List<(int, int)>();
        for (var u = 0; u < vertices.Count; u++)
        {
            for (var v = 0; v < vertices.Count; v++)
            {
                if (reach[u, v])
                {
                    expected.Add((u, v));
                }
            }
        }

        var index = Index(graph);
        Assert.Equal(expected, closure.Edges.Select(edge => (index[edge.Source], index[edge.Target])));
        foreach (var edge in closure.Edges.Where(edge => edge.Weight >= 0))
        {
            Assert.Equal(graph.Edges.First(original => index[original.Source] == index[edge.Source] && index[original.Target] == index[edge.Target]), edge);
        }
    }

    private static void AssertReduction<TVertex>(DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph)
        where TVertex : notnull
    {
        var reach = ShapeGraphs.Reachability(graph);
        var index = Index(graph);
        var expected = new List<WEdge<TVertex>>();
        var seen = new HashSet<(int, int)>();
        foreach (var edge in graph.Edges)
        {
            var (u, v) = (index[edge.Source], index[edge.Target]);
            if (!seen.Add((u, v)))
            {
                continue;
            }

            var implied = graph.OutEdges(edge.Source).Any(other => index[other.Target] != v && reach[index[other.Target], v]);
            if (!implied)
            {
                expected.Add(edge);
            }
        }

        var reduction = graph.TransitiveReduction();
        Assert.Equal(graph.Vertices, reduction.Vertices);
        Assert.Equal(expected, reduction.Edges);
        var reduced = ShapeGraphs.Reachability(reduction);
        Assert.Equal(reach.Cast<bool>(), reduced.Cast<bool>());
    }

    private static Dictionary<TVertex, int> Index<TVertex>(DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph)
        where TVertex : notnull
    {
        var index = new Dictionary<TVertex, int>(graph.VertexComparer);
        foreach (var vertex in graph.Vertices)
        {
            index[vertex] = index.Count;
        }

        return index;
    }
}
