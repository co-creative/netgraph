using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class IsomorphismTests
{
    private readonly record struct WeightedEdge(string Source, string Target, int Weight) : IEdge<string>;

    [Test]
    public async Task Petersen_graph_is_isomorphic_to_a_relabelled_and_reordered_copy()
    {
        var petersen = Graph.CreateUndirected<int>(PetersenEdges());
        var random = new Random(7);
        var permutation = Enumerable.Range(0, 10).OrderBy(_ => random.Next()).ToArray();
        var relabelled = Graph.CreateUndirected<int>(
            PetersenEdges().Select(e => new Edge<int>(100 + permutation[e.Target], 100 + permutation[e.Source])).OrderBy(_ => random.Next()));

        var result = petersen.FindIsomorphism(relabelled);

        await Assert.That(result.IsIsomorphic).IsTrue();
        await AssertValidIsomorphism(petersen.Edges, relabelled.Edges, result.Mapping, directed: false);
        await Assert.That(petersen.IsIsomorphicTo(relabelled)).IsTrue();
    }

    [Test]
    public async Task Petersen_graph_is_not_isomorphic_to_the_pentagonal_prism()
    {
        // Both are 3-regular on 10 vertices with 15 edges; the prism has 4-cycles, the Petersen graph has none.
        var petersen = Graph.CreateUndirected<int>(PetersenEdges());
        var prism = Graph.CreateUndirected<int>(Enumerable.Range(0, 5).SelectMany(i => new Edge<int>[]
        {
            new(i, (i + 1) % 5),
            new(5 + i, 5 + ((i + 1) % 5)),
            new(i, 5 + i),
        }));

        var result = petersen.FindIsomorphism(prism);

        await Assert.That(result.IsIsomorphic).IsFalse();
        await Assert.That(result.Mapping).IsEmpty();
    }

    [Test]
    public async Task Six_cycle_is_not_isomorphic_to_two_triangles_with_the_same_degree_sequence()
    {
        var cycle = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "e"), ("e", "f"), ("f", "a")]);
        var triangles = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("d", "e"), ("e", "f"), ("f", "d")]);

        await Assert.That(cycle.IsIsomorphicTo(triangles)).IsFalse();
        await Assert.That(triangles.IsIsomorphicTo(cycle)).IsFalse();
    }

    [Test]
    public async Task Directed_cycle_is_isomorphic_to_a_cycle_written_the_other_way_round()
    {
        var cycle = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);
        var reversed = Graph.CreateDirected<string>([("y", "x"), ("z", "y"), ("x", "z")]);

        var result = cycle.FindIsomorphism(reversed);

        await Assert.That(result.IsIsomorphic).IsTrue();
        await AssertValidIsomorphism(cycle.Edges, reversed.Edges, result.Mapping, directed: true);
    }

    [Test]
    public async Task Direction_matters_for_directed_graphs()
    {
        var chain = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);
        var converging = Graph.CreateDirected<string>([("a", "b"), ("c", "b")]);
        var undirectedChain = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var undirectedConverging = Graph.CreateUndirected<string>([("a", "b"), ("c", "b")]);

        await Assert.That(chain.IsIsomorphicTo(converging)).IsFalse();
        await Assert.That(undirectedChain.IsIsomorphicTo(undirectedConverging)).IsTrue();
    }

    [Test]
    public async Task Parallel_edges_must_have_equal_multiplicity()
    {
        var doubled = Graph.CreateUndirected<string>([("a", "b"), ("a", "b"), ("b", "c")]);
        var doubledElsewhere = Graph.CreateUndirected<string>([("x", "y"), ("y", "z"), ("z", "y")]);

        var result = doubled.FindIsomorphism(doubledElsewhere);
        await Assert.That(result.IsIsomorphic).IsTrue();
        await Assert.That(result.Mapping).IsEquivalentTo(new Dictionary<string, string> { ["a"] = "z", ["b"] = "y", ["c"] = "x" }, CollectionOrdering.Matching);

        // Same vertex count, edge count and degrees (2, 2, 2, 2); only the multiplicities differ.
        var twoDoubleEdges = Graph.CreateUndirected<string>([("a", "b"), ("a", "b"), ("c", "d"), ("c", "d")]);
        var square = Graph.CreateUndirected<string>([("w", "x"), ("x", "y"), ("y", "z"), ("z", "w")]);
        await Assert.That(twoDoubleEdges.IsIsomorphicTo(square)).IsFalse();

        var directedDoubled = Graph.CreateDirected<string>([("a", "b"), ("a", "b"), ("b", "a")]);
        var directedOtherWay = Graph.CreateDirected<string>([("x", "y"), ("y", "x"), ("y", "x")]);
        await Assert.That(directedDoubled.IsIsomorphicTo(directedOtherWay)).IsTrue();
    }

    [Test]
    public async Task Self_loops_must_sit_on_corresponding_vertices()
    {
        var loopOnEnd = Graph.CreateUndirected<string>([("a", "b"), ("b", "b")]);
        var loopOnStart = Graph.CreateUndirected<string>([("x", "x"), ("x", "y")]);
        var result = loopOnEnd.FindIsomorphism(loopOnStart);
        await Assert.That(result.IsIsomorphic).IsTrue();
        await Assert.That(result.Mapping["b"]).IsEqualTo("x");

        // A square with loops on two adjacent corners versus two opposite corners: same degree sequence.
        var adjacentLoops = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a"), ("a", "a"), ("b", "b")]);
        var oppositeLoops = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a"), ("a", "a"), ("c", "c")]);
        await Assert.That(adjacentLoops.IsIsomorphicTo(oppositeLoops)).IsFalse();

        var directedLoop = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "c")]);
        var directedLoopMoved = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "a")]);
        await Assert.That(directedLoop.IsIsomorphicTo(directedLoopMoved)).IsFalse();
    }

    [Test]
    public async Task Empty_graphs_are_isomorphic_with_an_empty_mapping()
    {
        var first = Graph.CreateDirected<string>();
        var second = Graph.CreateDirected<string>();
        var single = Graph.CreateDirected<string>();
        single.AddVertex("a");

        var result = first.FindIsomorphism(second);

        await Assert.That(result.IsIsomorphic).IsTrue();
        await Assert.That(result.Mapping).IsEmpty();
        await Assert.That(first.IsIsomorphicTo(single)).IsFalse();
        await Assert.That(single.FindSubgraphIsomorphisms(first)).HasSingleItem();
    }

    [Test]
    public async Task Isolated_vertices_are_mapped_too()
    {
        var first = Graph.CreateUndirected<string>([("a", "b")]);
        first.AddVertex("c");
        var second = Graph.CreateUndirected<string>();
        second.AddVertex("z");
        second.AddEdge(("x", "y"));

        var result = first.FindIsomorphism(second);

        await Assert.That(result.IsIsomorphic).IsTrue();
        await Assert.That(result.Mapping["c"]).IsEqualTo("z");
    }

    [Test]
    public async Task Graphs_with_different_edge_types_can_be_compared_with_an_edge_predicate()
    {
        var plain = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);
        var weighted = Graph.CreateDirected<string, WeightedEdge>([new("x", "y", 1), new("y", "z", 2)]);

        await Assert.That(plain.IsIsomorphicTo(weighted)).IsTrue();
        await Assert.That(plain.IsIsomorphicTo(weighted, edgeMatch: (edge, image) => image.Weight == (edge.Source == "a" ? 1 : 2))).IsTrue();
        await Assert.That(plain.IsIsomorphicTo(weighted, edgeMatch: (_, image) => image.Weight == 1)).IsFalse();
    }

    [Test]
    public async Task Parallel_edges_are_paired_one_to_one_under_the_edge_predicate()
    {
        // A first-fit pairing would give the weight-1 edge the weight-2 image and leave nothing for the weight-2 edge.
        var pattern = Graph.CreateUndirected<string, WeightedEdge>([new("a", "b", 1), new("a", "b", 2)]);
        var host = Graph.CreateUndirected<string, WeightedEdge>([new("x", "y", 2), new("x", "y", 1)]);
        var heavy = Graph.CreateUndirected<string, WeightedEdge>([new("x", "y", 2), new("x", "y", 2)]);

        await Assert.That(pattern.IsIsomorphicTo(host, edgeMatch: (edge, image) => edge.Weight <= image.Weight)).IsTrue();
        await Assert.That(heavy.IsIsomorphicTo(host, edgeMatch: (edge, image) => edge.Weight >= image.Weight)).IsTrue();
        await Assert.That(heavy.IsIsomorphicTo(host, edgeMatch: (edge, image) => edge.Weight <= image.Weight)).IsFalse();
    }

    [Test]
    public async Task Vertex_predicate_restricts_the_mapping()
    {
        var path = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var other = Graph.CreateUndirected<string>([("x", "y"), ("y", "z")]);

        var result = path.FindIsomorphism(other, vertexMatch: (vertex, image) => vertex != "a" || image == "z");

        await Assert.That(result.IsIsomorphic).IsTrue();
        await Assert.That(result.Mapping["a"]).IsEqualTo("z");
        await Assert.That(result.Mapping["c"]).IsEqualTo("x");
        await Assert.That(path.IsIsomorphicTo(other, vertexMatch: (vertex, image) => vertex != "b" || image == "x")).IsFalse();
    }

    [Test]
    public async Task The_mapping_is_the_same_on_every_run()
    {
        var petersen = Graph.CreateUndirected<int>(PetersenEdges());
        var copy = Graph.CreateUndirected<int>(PetersenEdges());

        var first = petersen.FindIsomorphism(copy).Mapping.ToArray();
        var second = petersen.FindIsomorphism(copy).Mapping.ToArray();

        await Assert.That(second).IsEquivalentTo(first, CollectionOrdering.Matching);
        await Assert.That(first.Select(pair => pair.Key)).IsEquivalentTo(petersen.Vertices, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Graphs_with_many_small_components_are_matched_component_by_component()
    {
        // Isolated vertices, disjoint edges and disjoint triangles: many component roots share a color.
        var edges = Enumerable.Range(0, 500).Select(i => new Edge<int>(10_000 + (2 * i), 10_000 + (2 * i) + 1))
            .Concat(Enumerable.Range(0, 300).SelectMany(i => new Edge<int>[]
            {
                new(20_000 + (3 * i), 20_000 + (3 * i) + 1),
                new(20_000 + (3 * i) + 1, 20_000 + (3 * i) + 2),
                new(20_000 + (3 * i) + 2, 20_000 + (3 * i)),
            }))
            .ToArray();
        var random = new Random(3);
        var vertices = Enumerable.Range(0, 2000).Concat(edges.SelectMany(e => new[] { e.Source, e.Target })).Distinct().ToArray();
        var permutation = vertices.Zip(vertices.OrderBy(_ => random.Next()), (from, to) => (from, to)).ToDictionary(p => p.from, p => p.to + 100_000);

        var graph = Graph.CreateUndirected<int>();
        var copy = Graph.CreateUndirected<int>();
        foreach (var vertex in vertices)
        {
            graph.AddVertex(vertex);
        }

        foreach (var vertex in vertices.OrderBy(_ => random.Next()))
        {
            copy.AddVertex(permutation[vertex]);
        }

        graph.AddEdges(edges);
        copy.AddEdges(edges.Select(e => new Edge<int>(permutation[e.Target], permutation[e.Source])).OrderBy(_ => random.Next()));

        var result = graph.FindIsomorphism(copy);

        await Assert.That(result.IsIsomorphic).IsTrue();
        await AssertValidIsomorphism(graph.Edges, copy.Edges, result.Mapping, directed: false);
        await Assert.That(graph.IsIsomorphicTo(Graph.CreateUndirected<int>(copy.Edges.Skip(1)))).IsFalse();
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Random_graph_is_isomorphic_to_a_random_relabelling_of_itself(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 30);
        var random = new Random(seed + 1);
        var permutation = Enumerable.Range(0, shape.VertexCount).OrderBy(_ => random.Next()).ToArray();
        var edges = shape.Edges.Select(e => new Edge<int>(e.Source, e.Target)).ToArray();
        var relabelledEdges = edges.Select(e => new Edge<int>(permutation[e.Source] + 1000, permutation[e.Target] + 1000)).OrderBy(_ => random.Next()).ToArray();

        var directed = Graph.CreateDirected<int>();
        var directedCopy = Graph.CreateDirected<int>();
        var undirected = Graph.CreateUndirected<int>();
        var undirectedCopy = Graph.CreateUndirected<int>();
        foreach (var vertex in Enumerable.Range(0, shape.VertexCount))
        {
            directed.AddVertex(vertex);
            undirected.AddVertex(vertex);
        }

        foreach (var vertex in permutation.OrderBy(_ => random.Next()))
        {
            directedCopy.AddVertex(vertex + 1000);
            undirectedCopy.AddVertex(vertex + 1000);
        }

        directed.AddEdges(edges);
        undirected.AddEdges(edges);
        directedCopy.AddEdges(relabelledEdges);
        undirectedCopy.AddEdges(relabelledEdges);

        var directedResult = directed.FindIsomorphism(directedCopy);
        await Assert.That(directedResult.IsIsomorphic).IsTrue();
        await AssertValidIsomorphism(directed.Edges, directedCopy.Edges, directedResult.Mapping, directed: true);

        var undirectedResult = undirected.FindIsomorphism(undirectedCopy);
        await Assert.That(undirectedResult.IsIsomorphic).IsTrue();
        await AssertValidIsomorphism(undirected.Edges, undirectedCopy.Edges, undirectedResult.Mapping, directed: false);
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Isomorphism_agrees_with_brute_force_on_small_random_graphs(int seed)
    {
        var random = new Random(seed);
        var vertexCount = random.Next(1, 6);
        var edgeCount = random.Next(0, 7);
        var first = RandomEdges(random, vertexCount, edgeCount);

        // Half of the time the second graph is the first with one edge moved, which keeps the cheap invariants close.
        var second = random.Next(2) == 0 ? RandomEdges(random, vertexCount, edgeCount) : MoveOneEdge(random, first, vertexCount);

        foreach (var directed in new[] { true, false })
        {
            var expected = BruteForceMappings(vertexCount, first, vertexCount, second, directed, induced: false).Any();
            var actual = directed
                ? Build(Graph.CreateDirected<int>(), vertexCount, first).IsIsomorphicTo(Build(Graph.CreateDirected<int>(), vertexCount, second))
                : Build(Graph.CreateUndirected<int>(), vertexCount, first).IsIsomorphicTo(Build(Graph.CreateUndirected<int>(), vertexCount, second));
            await Assert.That(actual).IsEqualTo(expected);
        }
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Subgraph_isomorphisms_agree_with_brute_force_on_small_random_graphs(int seed)
    {
        var random = new Random(seed);
        var hostCount = random.Next(1, 7);
        var host = RandomEdges(random, hostCount, random.Next(0, 10));
        var patternCount = random.Next(0, Math.Min(hostCount, 3) + 1);
        var pattern = RandomEdges(random, patternCount, patternCount == 0 ? 0 : random.Next(0, 4));

        foreach (var directed in new[] { true, false })
        {
            var expected = BruteForceMappings(patternCount, pattern, hostCount, host, directed, induced: true)
                .Select(Format)
                .ToHashSet();
            var actual = (directed
                    ? Build(Graph.CreateDirected<int>(), hostCount, host).FindSubgraphIsomorphisms(Build(Graph.CreateDirected<int>(), patternCount, pattern))
                    : Build(Graph.CreateUndirected<int>(), hostCount, host).FindSubgraphIsomorphisms(Build(Graph.CreateUndirected<int>(), patternCount, pattern)))
                .Select(mapping => Format(Enumerable.Range(0, patternCount).Select(v => mapping[v]).ToArray()))
                .ToList();

            await Assert.That(actual.Distinct().Count()).IsEqualTo(actual.Count);
            await Assert.That(actual.Order()).IsEquivalentTo(expected.Order(), CollectionOrdering.Matching);
        }

        static string Format(int[] mapping) => string.Join(",", mapping);
    }

    [Test]
    public async Task Complete_graph_on_four_vertices_contains_24_triangle_mappings()
    {
        // Four triangles (one per choice of three vertices), each matched in 3! = 6 ways.
        var k4 = Graph.CreateUndirected<int>([(1, 2), (1, 3), (1, 4), (2, 3), (2, 4), (3, 4)]);
        var triangle = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);
        var k4Strings = Graph.CreateUndirected<string>(k4.Edges.Select(e => new Edge<string>($"{e.Source}", $"{e.Target}")));

        var mappings = k4Strings.FindSubgraphIsomorphisms(triangle).ToList();

        await Assert.That(mappings.Count).IsEqualTo(24);
        await Assert.That(mappings.Select(m => string.Join(",", m.Values.Order())).Distinct().Count()).IsEqualTo(4);
        foreach (var mapping in mappings)
        {
            await Assert.That(mapping.Values.Distinct().Count()).IsEqualTo(3);
        }
        await Assert.That(mappings[0]).IsEquivalentTo(new Dictionary<string, string> { ["a"] = "1", ["b"] = "2", ["c"] = "3" }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Subgraph_matches_are_induced()
    {
        var path = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var triangle = Graph.CreateUndirected<string>([("x", "y"), ("y", "z"), ("z", "x")]);
        var square = Graph.CreateUndirected<string>([("1", "2"), ("2", "3"), ("3", "4"), ("4", "1")]);

        // Every three vertices of a triangle are joined by a third edge, so a path never occurs as an induced subgraph.
        await Assert.That(triangle.FindSubgraphIsomorphisms(path)).IsEmpty();

        // In a square, each vertex is the middle of one induced path, in two directions.
        await Assert.That(square.FindSubgraphIsomorphisms(path).Count()).IsEqualTo(8);
    }

    [Test]
    public async Task Subgraph_pattern_that_is_not_present_yields_nothing()
    {
        var tree = Graph.CreateDirected<string>([("r", "a"), ("r", "b"), ("a", "c")]);
        var cycle = Graph.CreateDirected<string>([("x", "y"), ("y", "x")]);
        var tooLarge = Graph.CreateDirected<string>([("1", "2"), ("2", "3"), ("3", "4"), ("4", "5")]);

        await Assert.That(tree.FindSubgraphIsomorphisms(cycle)).IsEmpty();
        await Assert.That(tree.FindSubgraphIsomorphisms(tooLarge)).IsEmpty();
    }

    [Test]
    public async Task Subgraph_vertex_predicate_restricts_the_matches()
    {
        var k4 = Graph.CreateUndirected<string>([("1", "2"), ("1", "3"), ("1", "4"), ("2", "3"), ("2", "4"), ("3", "4")]);
        var triangle = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);

        var mappings = k4.FindSubgraphIsomorphisms(triangle, vertexMatch: (vertex, image) => vertex != "a" || image == "1").ToList();

        await Assert.That(mappings.Count).IsEqualTo(6);
        foreach (var mapping in mappings)
        {
            await Assert.That(mapping["a"]).IsEqualTo("1");
        }
    }

    [Test]
    public async Task Subgraph_search_is_lazy_and_cancellable()
    {
        var k4 = Graph.CreateUndirected<string>([("1", "2"), ("1", "3"), ("1", "4"), ("2", "3"), ("2", "4"), ("3", "4")]);
        var triangle = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);
        using var source = new CancellationTokenSource();

        using var enumerator = k4.FindSubgraphIsomorphisms(triangle, cancellationToken: source.Token).GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        source.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => enumerator.MoveNext());
    }

    [Test]
    public void Pre_cancelled_token_throws()
    {
        var empty = Graph.CreateUndirected<string>();
        var directed = Graph.CreateDirected<string>([("a", "b")]);
        var cancelled = new CancellationToken(canceled: true);

        Assert.ThrowsExactly<OperationCanceledException>(() => empty.IsIsomorphicTo(empty, cancellationToken: cancelled));
        Assert.ThrowsExactly<OperationCanceledException>(() => directed.FindIsomorphism(directed, cancellationToken: cancelled));
        var lazy = directed.FindSubgraphIsomorphisms(directed, cancellationToken: cancelled);
        Assert.ThrowsExactly<OperationCanceledException>(() => lazy.ToList());
    }

    [Test]
    public async Task Null_arguments_throw_eagerly()
    {
        var directed = Graph.CreateDirected<string>([("a", "b")]);
        var undirected = Graph.CreateUndirected<string>([("a", "b")]);
        IReadOnlyDirectedGraph<string, Edge<string>> nullDirected = null!;
        IReadOnlyUndirectedGraph<string, Edge<string>> nullUndirected = null!;

        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => nullDirected.IsIsomorphicTo(directed)).ParamName).IsEqualTo("graph");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => directed.IsIsomorphicTo(nullDirected)).ParamName).IsEqualTo("other");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => nullUndirected.FindIsomorphism(undirected)).ParamName).IsEqualTo("graph");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => undirected.FindIsomorphism(nullUndirected)).ParamName).IsEqualTo("other");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => nullDirected.FindSubgraphIsomorphisms(directed)).ParamName).IsEqualTo("graph");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => directed.FindSubgraphIsomorphisms(nullDirected)).ParamName).IsEqualTo("pattern");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => nullUndirected.FindSubgraphIsomorphisms(undirected)).ParamName).IsEqualTo("graph");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => undirected.FindSubgraphIsomorphisms(nullUndirected)).ParamName).IsEqualTo("pattern");
    }

    [Test]
    public async Task Facade_exposes_isomorphism_for_both_graph_kinds()
    {
        var cycle = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);
        var other = Graph.CreateDirected<string>([("x", "y"), ("y", "z"), ("z", "x")]);
        var square = Graph.CreateUndirected<string>([("1", "2"), ("2", "3"), ("3", "4"), ("4", "1")]);
        var path = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);

        await Assert.That(cycle.Algorithms().Structure().IsIsomorphicTo(other)).IsTrue();
        await Assert.That(cycle.Algorithms().Structure().FindIsomorphism(other).Mapping["a"]).IsEqualTo("x");
        await Assert.That(cycle.Algorithms().Structure().FindSubgraphIsomorphisms(other).Count()).IsEqualTo(3);
        await Assert.That(square.Algorithms().Structure().IsIsomorphicTo(path)).IsFalse();
        await Assert.That(square.Algorithms().Structure().FindIsomorphism(path).IsIsomorphic).IsFalse();
        await Assert.That(square.Algorithms().Structure().FindSubgraphIsomorphisms(path).Count()).IsEqualTo(8);
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 1; seed <= 150; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    private static Edge<int>[] PetersenEdges() =>
    [
        .. Enumerable.Range(0, 5).SelectMany(i => new Edge<int>[]
        {
            new(i, (i + 1) % 5),
            new(i, i + 5),
            new(5 + i, 5 + ((i + 2) % 5)),
        }),
    ];

    private static (int Source, int Target)[] RandomEdges(Random random, int vertexCount, int edgeCount) =>
        vertexCount == 0
            ? []
            : [.. Enumerable.Range(0, edgeCount).Select(_ => (random.Next(vertexCount), random.Next(vertexCount)))];

    private static (int Source, int Target)[] MoveOneEdge(Random random, (int Source, int Target)[] edges, int vertexCount)
    {
        var copy = edges.ToArray();
        if (copy.Length > 0)
        {
            copy[random.Next(copy.Length)] = (random.Next(vertexCount), random.Next(vertexCount));
        }

        return copy;
    }

    private static TGraph Build<TGraph>(TGraph graph, int vertexCount, (int Source, int Target)[] edges)
        where TGraph : class
    {
        switch (graph)
        {
            case DirectedAdjacencyGraph<int, Edge<int>> directed:
                for (var v = 0; v < vertexCount; v++)
                {
                    directed.AddVertex(v);
                }

                directed.AddEdges(edges.Select(e => new Edge<int>(e.Source, e.Target)));
                break;
            case UndirectedGraph<int, Edge<int>> undirected:
                for (var v = 0; v < vertexCount; v++)
                {
                    undirected.AddVertex(v);
                }

                undirected.AddEdges(edges.Select(e => new Edge<int>(e.Source, e.Target)));
                break;
        }

        return graph;
    }

    /// <summary>Every injective map whose edge multiplicities agree on all pattern vertex pairs (induced, or full isomorphism).</summary>
    private static IEnumerable<int[]> BruteForceMappings(
        int patternCount, (int Source, int Target)[] pattern, int hostCount, (int Source, int Target)[] host, bool directed, bool induced)
    {
        if (!induced && (patternCount != hostCount || pattern.Length != host.Length))
        {
            yield break;
        }

        var patternCounts = Multiplicities(pattern, directed);
        var hostCounts = Multiplicities(host, directed);
        foreach (var mapping in InjectiveMaps(patternCount, hostCount))
        {
            var valid = true;
            for (var a = 0; a < patternCount && valid; a++)
            {
                for (var b = 0; b < patternCount && valid; b++)
                {
                    valid = Count(patternCounts, a, b, directed) == Count(hostCounts, mapping[a], mapping[b], directed);
                }
            }

            if (valid)
            {
                yield return mapping;
            }
        }

        static Dictionary<(int, int), int> Multiplicities((int Source, int Target)[] edges, bool directed)
        {
            var counts = new Dictionary<(int, int), int>();
            foreach (var (source, target) in edges)
            {
                var key = directed || source <= target ? (source, target) : (target, source);
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }

            return counts;
        }

        static int Count(Dictionary<(int, int), int> counts, int a, int b, bool directed) =>
            counts.GetValueOrDefault(directed || a <= b ? (a, b) : (b, a));
    }

    private static IEnumerable<int[]> InjectiveMaps(int length, int range)
    {
        var current = new int[length];
        var used = new bool[range];
        return Extend(0);

        IEnumerable<int[]> Extend(int index)
        {
            if (index == length)
            {
                yield return current.ToArray();
                yield break;
            }

            for (var value = 0; value < range; value++)
            {
                if (used[value])
                {
                    continue;
                }

                used[value] = true;
                current[index] = value;
                foreach (var map in Extend(index + 1))
                {
                    yield return map;
                }

                used[value] = false;
            }
        }
    }

    /// <summary>The mapping is a bijection that carries every edge onto an edge with the same multiplicity.</summary>
    private static async Task AssertValidIsomorphism<TVertex, TEdge, TOtherEdge>(
        IEnumerable<TEdge> edges, IEnumerable<TOtherEdge> otherEdges, IReadOnlyDictionary<TVertex, TVertex> mapping, bool directed)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TOtherEdge : IEdge<TVertex>
    {
        await Assert.That(mapping.Values.Distinct().Count()).IsEqualTo(mapping.Count);
        var expected = Count(edges.Select(e => (mapping[e.Source], mapping[e.Target])));
        var actual = Count(otherEdges.Select(e => (e.Source, e.Target)));
        await Assert.That(actual.OrderBy(p => p.Key.ToString())).IsEquivalentTo(expected.OrderBy(p => p.Key.ToString()), CollectionOrdering.Matching);

        Dictionary<string, int> Count(IEnumerable<(TVertex Source, TVertex Target)> pairs)
        {
            var counts = new Dictionary<string, int>();
            foreach (var (source, target) in pairs)
            {
                var a = source.ToString()!;
                var b = target.ToString()!;
                var key = directed || string.CompareOrdinal(a, b) <= 0 ? $"{a}->{b}" : $"{b}->{a}";
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }

            return counts;
        }
    }
}
