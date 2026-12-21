using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class TransitiveClosureAndReductionTests
{
    private sealed record Dependency(string Source, string Target, string Label) : IEdge<string>;

    [Test]
    public async Task Closure_adds_an_edge_for_every_vertex_reachable_by_a_path()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "d")]);
        graph.AddVertex("e");

        var closure = graph.TransitiveClosure();

        await Assert.That(closure.Vertices).IsEquivalentTo(["a", "b", "c", "d", "e"], CollectionOrdering.Matching);
        await Assert.That(closure.Edges.Select(edge => $"{edge.Source} {edge.Target}")).IsEquivalentTo(["a b", "a c", "a d", "b c", "b d", "c d"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Closure_keeps_existing_edges_and_creates_the_others_with_the_factory()
    {
        var existing = new Dependency("a", "b", "declared");
        var graph = Graph.CreateDirected<string, Dependency>([existing, new("b", "c", "declared"), new("a", "b", "duplicate")]);

        var closure = graph.TransitiveClosure((source, target) => new Dependency(source, target, "implied"));

        await Assert.That(closure.EdgeCount).IsEqualTo(3);
        await Assert.That(closure.Edges[0]).IsSameReferenceAs(existing);
        await Assert.That(closure.Edges[1]).IsEqualTo(new Dependency("a", "c", "implied"));
        await Assert.That(closure.Edges[2].Label).IsEqualTo("declared");
    }

    [Test]
    public async Task Closure_gives_vertices_on_a_cycle_a_self_loop()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3), (4, 4)]);

        var closure = graph.TransitiveClosure();

        await Assert.That(closure.Edges.Select(edge => (edge.Source, edge.Target))).IsEquivalentTo([(1, 1), (1, 2), (1, 3), (2, 1), (2, 2), (2, 3), (4, 4)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Closure_keeps_the_vertex_comparer()
    {
        var graph = Graph.CreateDirected<string>(StringComparer.OrdinalIgnoreCase);
        graph.AddEdge(("a", "B"));
        graph.AddEdge(("b", "c"));

        var closure = graph.TransitiveClosure();

        await Assert.That(closure.VertexComparer).IsSameReferenceAs(StringComparer.OrdinalIgnoreCase);
        await Assert.That(closure.EdgeCount).IsEqualTo(3);
        await Assert.That(closure.Edges).Contains(edge => edge is { Source: "a", Target: "c" });
    }

    [Test]
    public async Task Reduction_removes_edges_implied_by_longer_paths()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c"), ("c", "d"), ("a", "d"), ("b", "d")]);

        var reduction = graph.TransitiveReduction();

        await Assert.That(reduction.Vertices).IsEquivalentTo(graph.Vertices, CollectionOrdering.Matching);
        await Assert.That(reduction.Edges.Select(edge => $"{edge.Source} {edge.Target}")).IsEquivalentTo(["a b", "b c", "c d"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Reduction_keeps_the_first_of_parallel_edges_and_the_original_edge_objects()
    {
        var first = new Dependency("a", "b", "first");
        var graph = Graph.CreateDirected<string, Dependency>([first, new("a", "b", "second"), new("b", "c", "x")]);
        graph.AddVertex("z");

        var reduction = graph.TransitiveReduction();

        await Assert.That(reduction.EdgeCount).IsEqualTo(2);
        await Assert.That(reduction.Edges[0]).IsSameReferenceAs(first);
        await Assert.That(reduction.Vertices).Contains("z");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Reduction_of_a_cyclic_graph_throws(bool selfLoop)
    {
        var graph = selfLoop
            ? Graph.CreateDirected<int>([(1, 2), (2, 2)])
            : Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1)]);

        Assert.ThrowsExactly<InvalidOperationException>(() => graph.TransitiveReduction());
    }

    [Test]
    public async Task Reduction_of_the_condensation_handles_cyclic_graphs()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3), (1, 3), (3, 4), (1, 4)]);

        var reduction = graph.Condensation().Graph.TransitiveReduction();

        await Assert.That(reduction.Edges.Select(edge => (edge.Source, edge.Target))).IsEquivalentTo([(0, 1), (1, 2)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Empty_graph_gives_empty_results()
    {
        var graph = Graph.CreateDirected<int>();

        await Assert.That(graph.TransitiveClosure().VertexCount).IsEqualTo(0);
        await Assert.That(graph.TransitiveReduction().VertexCount).IsEqualTo(0);
    }

    [Test]
    public async Task Arguments_are_checked()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);
        IReadOnlyDirectedGraph<int, Edge<int>> none = null!;

        Assert.ThrowsExactly<ArgumentNullException>(() => none.TransitiveClosure());
        Assert.ThrowsExactly<ArgumentNullException>(() => none.TransitiveClosure((s, t) => new Edge<int>(s, t)));
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.TransitiveClosure((Func<int, int, Edge<int>>)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => none.TransitiveReduction());
    }

    [Test]
    public async Task A_cancelled_token_stops_both()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => graph.TransitiveClosure(cancellation.Token));
        Assert.ThrowsExactly<OperationCanceledException>(() => graph.TransitiveReduction(cancellation.Token));
    }

    [Test]
    public async Task Long_paths_do_not_overflow_the_stack()
    {
        const int length = 2_000;
        var path = Graph.CreateDirected<int>([.. Enumerable.Range(0, length - 1).Select(i => new Edge<int>(i, i + 1))]);
        path.AddEdge((0, length - 1));

        await Assert.That(path.TransitiveReduction().EdgeCount).IsEqualTo(length - 1);
        await Assert.That(path.TransitiveClosure().EdgeCount).IsEqualTo(length * (length - 1) / 2);
    }

    [Test]
    public async Task Facade_exposes_closure_and_reduction()
    {
        var structure = Graph.CreateDirected<int>([(1, 2), (2, 3), (1, 3)]).Algorithms().Structure();

        await Assert.That(structure.TransitiveClosure().EdgeCount).IsEqualTo(3);
        await Assert.That(structure.TransitiveClosure((s, t) => new Edge<int>(s, t)).EdgeCount).IsEqualTo(3);
        await Assert.That(structure.TransitiveReduction().EdgeCount).IsEqualTo(2);
    }

    public static List<int> Seeds() => DifferentialTests.SeedData();

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Closure_agrees_with_reachability(int seed)
    {
        await AssertClosure(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Int));
        await AssertClosure(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.String));
        await AssertClosure(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Struct));
        await AssertClosure(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Class));
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Reduction_agrees_with_reachability(int seed)
    {
        await AssertReduction(Acyclic(GraphShape.Create(seed), VertexKinds.Int));
        await AssertReduction(Acyclic(GraphShape.Create(seed), VertexKinds.String));
        await AssertReduction(Acyclic(GraphShape.Create(seed), VertexKinds.Struct));
        await AssertReduction(Acyclic(GraphShape.Create(seed), VertexKinds.Class));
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

    private static async Task AssertClosure<TVertex>(DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph)
        where TVertex : notnull
    {
        var vertices = graph.Vertices;
        var reach = ShapeGraphs.Reachability(graph);
        var closure = graph.TransitiveClosure((source, target) => new WEdge<TVertex>(source, target, -1));

        await Assert.That(closure.Vertices).IsEquivalentTo(vertices, CollectionOrdering.Matching);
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
        await Assert.That(closure.Edges.Select(edge => (index[edge.Source], index[edge.Target]))).IsEquivalentTo(expected, CollectionOrdering.Matching);
        foreach (var edge in closure.Edges.Where(edge => edge.Weight >= 0))
        {
            await Assert.That(edge).IsEqualTo(graph.Edges.First(original => index[original.Source] == index[edge.Source] && index[original.Target] == index[edge.Target]));
        }
    }

    private static async Task AssertReduction<TVertex>(DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph)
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
        await Assert.That(reduction.Vertices).IsEquivalentTo(graph.Vertices, CollectionOrdering.Matching);
        await Assert.That(reduction.Edges).IsEquivalentTo(expected, CollectionOrdering.Matching);
        var reduced = ShapeGraphs.Reachability(reduction);
        await Assert.That(reduced.Cast<bool>()).IsEquivalentTo(reach.Cast<bool>(), CollectionOrdering.Matching);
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
