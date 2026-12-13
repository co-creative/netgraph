using Net.Code.Graph.Algorithms.Communities;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class CommunityDetectionTests
{
    private const double Precision = 1e-12;

    private readonly record struct Weighted(string Source, string Target, double Weight) : IEdge<string>;

    public static TheoryData<string> AlgorithmData() => ["louvain", "leiden", "label-propagation"];

    public static TheoryData<int> SeedData()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 150; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    // ---------- Modularity, checked against values worked out by hand with the NetworkX convention ----------

    [Fact]
    public void Modularity_of_two_triangles_split_at_the_bridge_is_five_fourteenths()
    {
        var graph = TwoTriangles();

        var modularity = graph.Modularity([["a", "b", "c"], ["d", "e", "f"]]);

        Assert.Equal(5d / 14d, modularity, Precision);
    }

    [Fact]
    public void Modularity_of_the_partition_with_one_community_is_zero()
    {
        var graph = TwoTriangles();

        Assert.Equal(0d, graph.Modularity([graph.Vertices]), Precision);
        Assert.Equal(0d, graph.Modularity(_ => 0), Precision);
    }

    [Fact]
    public void Self_loop_counts_once_inside_a_community_and_twice_in_the_degree()
    {
        // m = 2, degree(a) = 1 + 2 = 3, degree(b) = 1: Q = (1/2 − 9/16) + (0 − 1/16).
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("a", "a")]);

        Assert.Equal(-0.125d, graph.Modularity([["a"], ["b"]]), Precision);
        Assert.Equal(0d, graph.Modularity([["a", "b"]]), Precision);
    }

    [Fact]
    public void Weighted_modularity_uses_edge_weights()
    {
        // m = 3, degrees a = 2, b = 3, c = 1: Q = 2/3 − (5/6)² − (1/6)² = −1/18.
        var graph = Graph.CreateUndirected<string, Weighted>([new("a", "b", 2d), new("b", "c", 1d)]);

        Assert.Equal(-1d / 18d, graph.Modularity([["a", "b"], ["c"]], edge => edge.Weight), Precision);
        Assert.Equal(-1d / 18d, graph.Modularity(vertex => vertex == "c" ? 1 : 0, edge => edge.Weight), Precision);
    }

    [Fact]
    public void Resolution_scales_the_expected_weight()
    {
        // Q = 2 · (3/7 − γ · (7/14)²).
        var graph = TwoTriangles();

        Assert.Equal((6d / 7d) - 0.25d, graph.Modularity([["a", "b", "c"], ["d", "e", "f"]], resolution: 0.5d), Precision);
    }

    [Fact]
    public void Modularity_of_a_graph_without_edge_weight_is_zero()
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertices(["a", "b"]);

        Assert.Equal(0d, graph.Modularity([["a"], ["b"]]));
        Assert.Equal(0d, Graph.CreateUndirected<string>().Modularity([]));
    }

    [Fact]
    public void Modularity_accepts_empty_communities()
    {
        var graph = TwoTriangles();

        Assert.Equal(5d / 14d, graph.Modularity([["a", "b", "c"], [], ["d", "e", "f"]]), Precision);
    }

    [Fact]
    public void Modularity_rejects_a_partition_that_misses_a_vertex()
    {
        var exception = Assert.Throws<ArgumentException>(() => TwoTriangles().Modularity([["a", "b", "c"], ["d", "e"]]));
        Assert.Equal("communities", exception.ParamName);
    }

    [Fact]
    public void Modularity_rejects_a_vertex_in_two_communities()
    {
        var exception = Assert.Throws<ArgumentException>(() => TwoTriangles().Modularity([["a", "b", "c"], ["c", "d", "e", "f"]]));
        Assert.Equal("communities", exception.ParamName);
    }

    [Fact]
    public void Modularity_rejects_an_unknown_vertex()
    {
        var exception = Assert.Throws<ArgumentException>(() => TwoTriangles().Modularity([["a", "b", "c", "x"], ["d", "e", "f"]]));
        Assert.Equal("communities", exception.ParamName);
    }

    [Fact]
    public void Modularity_rejects_a_null_community()
    {
        var exception = Assert.Throws<ArgumentException>(() => TwoTriangles().Modularity([["a", "b", "c", "d", "e", "f"], null!]));
        Assert.Equal("communities", exception.ParamName);
    }

    // ---------- Detection ----------

    [Theory]
    [MemberData(nameof(AlgorithmData))]
    public void Two_cliques_joined_by_one_edge_are_two_communities(string algorithm)
    {
        var graph = Graph.CreateUndirected<int>([.. Clique(0, 5), .. Clique(5, 5), (4, 5)]);

        var result = Detect(graph, algorithm);

        Assert.Equal(2, result.Count);
        Assert.Equal([0, 1, 2, 3, 4], result.Communities[0]);
        Assert.Equal([5, 6, 7, 8, 9], result.Communities[1]);
        Assert.Equal(0, result.CommunityOf(0));
        Assert.Equal(1, result.CommunityOf(9));
    }

    [Theory]
    [InlineData("louvain")]
    [InlineData("leiden")]
    public void Karate_club_has_a_modularity_close_to_the_optimum(string algorithm)
    {
        var graph = KarateClub();
        Assert.Equal(34, graph.VertexCount);
        Assert.Equal(78, graph.EdgeCount);

        var result = Detect(graph, algorithm);

        // The best partition of Zachary's karate club has modularity 0.4198 with four communities.
        Assert.True(result.Modularity >= 0.41, $"modularity {result.Modularity}");
        Assert.InRange(result.Count, 3, 4);
        Assert.Equal(result.Modularity, graph.Modularity(result.Communities), Precision);
    }

    [Theory]
    [InlineData("louvain")]
    [InlineData("leiden")]
    public void Karate_club_stays_near_the_optimum_for_many_seeds(string algorithm)
    {
        var graph = KarateClub();

        // A shuffled order can end in a local optimum a little below the best; on average it stays close.
        var modularities = Enumerable.Range(0, 20).Select(seed => Detect(graph, algorithm, seed).Modularity).ToList();
        Assert.All(modularities, modularity => Assert.True(modularity >= 0.37, $"modularity {modularity}"));
        Assert.True(modularities.Average() >= 0.40, $"average modularity {modularities.Average()}");
    }

    [Theory]
    [InlineData("louvain")]
    [InlineData("leiden")]
    public void Ring_of_cliques_gives_one_community_per_clique(string algorithm)
    {
        var graph = RingOfCliques(cliques: 8, size: 5);

        var result = Detect(graph, algorithm);

        Assert.Equal(8, result.Count);
        for (var c = 0; c < 8; c++)
        {
            Assert.Equal(Enumerable.Range(c * 5, 5), result.Communities[c]);
        }
    }

    [Theory]
    [InlineData("louvain")]
    [InlineData("leiden")]
    public void Higher_resolution_resolves_cliques_that_modularity_merges(string algorithm)
    {
        // With 30 cliques of five, merging two neighbors raises modularity at γ = 1 (the resolution limit), but not at γ = 2.
        var graph = RingOfCliques(cliques: 30, size: 5);

        var coarse = Detect(graph, algorithm, resolution: 1d);
        var fine = Detect(graph, algorithm, resolution: 2d);

        Assert.True(coarse.Count < 30, $"{coarse.Count} communities at resolution 1");
        Assert.Equal(30, fine.Count);
    }

    [Theory]
    [InlineData("louvain")]
    [InlineData("leiden")]
    public void Resolution_zero_puts_each_connected_component_in_one_community(string algorithm)
    {
        var graph = TwoTriangles();
        graph.AddEdge(("x", "y"));

        var result = Detect(graph, algorithm, resolution: 0d);

        Assert.Equal(2, result.Count);
        Assert.Equal(["a", "b", "c", "d", "e", "f"], result.Communities[0]);
        Assert.Equal(["x", "y"], result.Communities[1]);
    }

    [Theory]
    [MemberData(nameof(AlgorithmData))]
    public void Empty_graph_has_no_communities(string algorithm)
    {
        var result = Detect(Graph.CreateUndirected<string>(), algorithm);

        Assert.Equal(0, result.Count);
        Assert.Empty(result.Communities);
        Assert.Equal(0d, result.Modularity);
    }

    [Theory]
    [MemberData(nameof(AlgorithmData))]
    public void Isolated_vertices_are_communities_of_their_own(string algorithm)
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertices(["a", "b", "c"]);

        var result = Detect(graph, algorithm);

        Assert.Equal([["a"], ["b"], ["c"]], result.Communities);
        Assert.Equal(0d, result.Modularity);
    }

    [Theory]
    [InlineData("louvain")]
    [InlineData("leiden")]
    public void Isolated_vertices_stay_alone_next_to_communities(string algorithm)
    {
        var graph = TwoTriangles();
        graph.AddVertex("z");

        var result = Detect(graph, algorithm);

        Assert.Equal(3, result.Count);
        Assert.Equal(["z"], result.Communities[2]);
        Assert.Equal(5d / 14d, result.Modularity, Precision);
    }

    [Theory]
    [MemberData(nameof(AlgorithmData))]
    public void Zero_weight_edges_do_not_join_communities(string algorithm)
    {
        var graph = Graph.CreateUndirected<string, Weighted>(
            [new("a", "b", 1d), new("b", "c", 1d), new("a", "c", 1d), new("c", "d", 0d), new("d", "e", 0d)]);

        var result = Detect(graph, algorithm, weight: edge => edge.Weight);

        Assert.Equal(["a", "b", "c"], result.Communities[0]);
        Assert.Equal(3, result.Count);
    }

    [Theory]
    [MemberData(nameof(AlgorithmData))]
    public void Heavy_edges_decide_the_communities(string algorithm)
    {
        // A four-cycle whose heavy edges pair a with b and c with d.
        var graph = Graph.CreateUndirected<string, Weighted>(
            [new("a", "b", 10d), new("b", "c", 1d), new("c", "d", 10d), new("d", "a", 1d)]);

        var result = Detect(graph, algorithm, weight: edge => edge.Weight);

        Assert.Equal([["a", "b"], ["c", "d"]], result.Communities);
        Assert.Equal(graph.Modularity(result.Communities, edge => edge.Weight), result.Modularity, Precision);
    }

    [Theory]
    [MemberData(nameof(AlgorithmData))]
    public void Same_seed_gives_the_same_partition(string algorithm)
    {
        var graph = KarateClub();

        var first = Detect(graph, algorithm, seed: 42);
        var second = Detect(graph, algorithm, seed: 42);
        var unseeded = Detect(graph, algorithm);
        var unseededAgain = Detect(graph, algorithm);

        Assert.Equal(first.Communities, second.Communities);
        Assert.Equal(first.Modularity, second.Modularity);
        Assert.Equal(unseeded.Communities, unseededAgain.Communities);
    }

    [Theory]
    [MemberData(nameof(AlgorithmData))]
    public void Communities_are_numbered_by_first_vertex_and_list_vertices_in_insertion_order(string algorithm)
    {
        var graph = KarateClub();

        var result = Detect(graph, algorithm, seed: 7);

        var order = graph.Vertices.Select((vertex, index) => (vertex, index)).ToDictionary(pair => pair.vertex, pair => pair.index);
        var firsts = result.Communities.Select(community => order[community[0]]).ToList();
        Assert.Equal(firsts.Order(), firsts);
        Assert.All(result.Communities, community => Assert.Equal(community.OrderBy(vertex => order[vertex]), community));
        Assert.Equal(0, result.CommunityOf(graph.Vertices[0]));
    }

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Every_algorithm_returns_a_partition_whose_modularity_it_reports(int seed)
    {
        var graph = RandomGraph(seed);

        foreach (var algorithm in new[] { "louvain", "leiden", "label-propagation" })
        {
            foreach (var runSeed in new int?[] { null, seed })
            {
                var result = Detect(graph, algorithm, runSeed, weight: edge => edge.Weight);
                AssertPartition(graph, result);
                Assert.Equal(graph.Modularity(result.Communities, edge => edge.Weight), result.Modularity, 1e-9);
            }
        }
    }

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Every_Leiden_community_is_connected(int seed)
    {
        var graph = RandomGraph(seed);

        foreach (var runSeed in new int?[] { null, seed })
        {
            AssertConnected(graph, graph.Leiden(seed: runSeed));
            AssertConnected(graph, graph.Leiden(edge => edge.Weight, resolution: 0.5d + (seed % 4), seed: runSeed));
        }
    }

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Leiden_and_Louvain_never_report_a_negative_modularity_on_a_graph_with_edges(int seed)
    {
        var graph = RandomGraph(seed);

        Assert.True(graph.Louvain().Modularity >= -Precision);
        Assert.True(graph.Leiden().Modularity >= -Precision);
    }

    [Fact]
    public void Leiden_is_at_least_as_good_as_the_singletons_on_karate_for_every_theta()
    {
        var graph = KarateClub();

        foreach (var theta in new[] { 1e-6, 0.01, 0.1, 1d })
        {
            var result = graph.Leiden(theta: theta, seed: 3);
            Assert.True(result.Modularity > 0.35, $"theta {theta}: {result.Modularity}");
            AssertConnected(graph, result);
        }
    }

    [Fact]
    public void Label_propagation_stops_after_max_iterations()
    {
        var result = KarateClub().LabelPropagation(maxIterations: 1);

        Assert.True(result.Count >= 1);
    }

    [Fact]
    public void Facade_exposes_community_detection()
    {
        var graph = Graph.CreateUndirected<int>([.. Clique(0, 4), .. Clique(4, 4), (3, 4)]);
        var communities = graph.Algorithms().Communities();

        Assert.Equal(2, communities.Louvain().Count);
        Assert.Equal(2, communities.Louvain(_ => 1d, seed: 1).Count);
        Assert.Equal(2, communities.Leiden().Count);
        Assert.Equal(2, communities.Leiden(_ => 1d, theta: 0.1d).Count);
        Assert.Equal(2, communities.LabelPropagation().Count);
        Assert.Equal(2, communities.LabelPropagation(_ => 1d, seed: 2).Count);
        var split = communities.Louvain();
        Assert.Equal(split.Modularity, communities.Modularity(split.Communities), Precision);
        Assert.Equal(split.Modularity, communities.Modularity(split.Communities, _ => 1d), Precision);
        Assert.Equal(split.Modularity, communities.Modularity(vertex => vertex / 4), Precision);
        Assert.Equal(split.Modularity, communities.Modularity(vertex => vertex / 4, _ => 1d), Precision);
    }

    [Fact]
    public void Works_with_record_struct_and_class_vertices()
    {
        var cells = Graph.CreateUndirected<Cell>([.. Clique(0, 4).Select(e => (new Cell(e.Item1, 0), new Cell(e.Item2, 0))), (new Cell(3, 0), new Cell(4, 0)), .. Clique(4, 4).Select(e => (new Cell(e.Item1, 0), new Cell(e.Item2, 0)))]);
        Assert.Equal(2, cells.Leiden().Count);

        var nodes = Graph.CreateUndirected<Node>(NodeNameComparer.Instance);
        foreach (var (source, target) in Clique(0, 4).Concat(Clique(4, 4)).Append((3, 4)))
        {
            nodes.AddEdge((new Node($"n{source}"), new Node($"N{target}")));
        }

        var result = nodes.Louvain();
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result.CommunityOf(new Node("n7")));
    }

    // ---------- Result contract ----------

    [Fact]
    public void Community_of_an_unknown_vertex_throws_and_try_returns_false()
    {
        var result = TwoTriangles().Louvain();

        Assert.Throws<KeyNotFoundException>(() => result.CommunityOf("x"));
        Assert.False(result.TryGetCommunityOf("x", out _));
        Assert.True(result.TryGetCommunityOf("e", out var community));
        Assert.Equal(1, community);
        Assert.Throws<ArgumentNullException>(() => result.CommunityOf(null!));
    }

    [Fact]
    public void Communities_cannot_be_changed_through_a_cast()
    {
        var result = TwoTriangles().Leiden();

        Assert.False(result.Communities is IList<IReadOnlyList<string>> { IsReadOnly: false });
        Assert.All(result.Communities, community => Assert.False(community is IList<string> { IsReadOnly: false }));
    }

    // ---------- Cancellation and validation ----------

    [Theory]
    [MemberData(nameof(AlgorithmData))]
    public void Pre_cancelled_token_throws(string algorithm)
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => Detect(TwoTriangles(), algorithm, cancellationToken: source.Token));
        Assert.ThrowsAny<OperationCanceledException>(() => Detect(Graph.CreateUndirected<string>(), algorithm, cancellationToken: source.Token));
    }

    [Fact]
    public void Arguments_are_validated()
    {
        var graph = TwoTriangles();
        IReadOnlyUndirectedGraph<string, Edge<string>> none = null!;

        Assert.Throws<ArgumentNullException>("graph", () => none.Louvain());
        Assert.Throws<ArgumentNullException>("graph", () => none.Leiden());
        Assert.Throws<ArgumentNullException>("graph", () => none.LabelPropagation());
        Assert.Throws<ArgumentNullException>("graph", () => none.Modularity(_ => 0));
        Assert.Throws<ArgumentNullException>("weight", () => graph.Louvain((Func<Edge<string>, double>)null!));
        Assert.Throws<ArgumentNullException>("weight", () => graph.Leiden((Func<Edge<string>, double>)null!));
        Assert.Throws<ArgumentNullException>("weight", () => graph.LabelPropagation((Func<Edge<string>, double>)null!));
        Assert.Throws<ArgumentNullException>("communities", () => graph.Modularity((IEnumerable<IEnumerable<string>>)null!));
        Assert.Throws<ArgumentNullException>("communityOf", () => graph.Modularity((Func<string, int>)null!));

        Assert.Throws<ArgumentOutOfRangeException>("resolution", () => graph.Louvain(resolution: -1d));
        Assert.Throws<ArgumentOutOfRangeException>("resolution", () => graph.Louvain(resolution: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>("resolution", () => graph.Leiden(resolution: double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>("resolution", () => graph.Modularity(_ => 0, resolution: -0.5d));
        Assert.Throws<ArgumentOutOfRangeException>("theta", () => graph.Leiden(theta: 0d));
        Assert.Throws<ArgumentOutOfRangeException>("theta", () => graph.Leiden(theta: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>("maxIterations", () => graph.LabelPropagation(maxIterations: 0));

        Assert.Throws<ArgumentOutOfRangeException>("weight", () => graph.Louvain(_ => -1d));
        Assert.Throws<ArgumentOutOfRangeException>("weight", () => graph.Leiden(_ => double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>("weight", () => graph.LabelPropagation(_ => double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>("weight", () => graph.Modularity(_ => 0, _ => -2d));
    }

    // ---------- Helpers ----------

    private static CommunityResult<TVertex> Detect<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        string algorithm,
        int? seed = null,
        double resolution = 1d,
        Func<TEdge, double>? weight = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        (algorithm, weight) switch
        {
            ("louvain", null) => graph.Louvain(resolution, seed, cancellationToken),
            ("louvain", _) => graph.Louvain(weight, resolution, seed, cancellationToken),
            ("leiden", null) => graph.Leiden(resolution, seed: seed, cancellationToken: cancellationToken),
            ("leiden", _) => graph.Leiden(weight, resolution, seed: seed, cancellationToken: cancellationToken),
            ("label-propagation", null) => graph.LabelPropagation(seed, cancellationToken: cancellationToken),
            ("label-propagation", _) => graph.LabelPropagation(weight, seed, cancellationToken: cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm)),
        };

    private static void AssertPartition<TVertex, TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph, CommunityResult<TVertex> result)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var seen = new HashSet<TVertex>(graph.VertexComparer);
        for (var c = 0; c < result.Count; c++)
        {
            Assert.NotEmpty(result.Communities[c]);
            foreach (var vertex in result.Communities[c])
            {
                Assert.True(seen.Add(vertex));
                Assert.Equal(c, result.CommunityOf(vertex));
            }
        }

        Assert.Equal(graph.VertexCount, seen.Count);
    }

    private static void AssertConnected<TVertex, TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph, CommunityResult<TVertex> result)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var comparer = graph.VertexComparer;
        foreach (var community in result.Communities)
        {
            var members = new HashSet<TVertex>(community, comparer);
            var reached = new HashSet<TVertex>(comparer) { community[0] };
            var stack = new Stack<TVertex>([community[0]]);
            while (stack.TryPop(out var vertex))
            {
                foreach (var edge in graph.AdjacentEdges(vertex))
                {
                    var other = comparer.Equals(edge.Source, vertex) ? edge.Target : edge.Source;
                    if (members.Contains(other) && reached.Add(other))
                    {
                        stack.Push(other);
                    }
                }
            }

            Assert.True(members.SetEquals(reached), $"community {{{string.Join(", ", community)}}} is not connected");
        }
    }

    private static UndirectedGraph<string, Edge<string>> TwoTriangles() =>
        Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("a", "c"), ("c", "d"), ("d", "e"), ("e", "f"), ("d", "f")]);

    private static IEnumerable<(int, int)> Clique(int first, int size)
    {
        for (var i = first; i < first + size; i++)
        {
            for (var j = i + 1; j < first + size; j++)
            {
                yield return (i, j);
            }
        }
    }

    private static UndirectedGraph<int, Edge<int>> RingOfCliques(int cliques, int size)
    {
        var graph = Graph.CreateUndirected<int>();
        for (var c = 0; c < cliques; c++)
        {
            foreach (var edge in Clique(c * size, size))
            {
                graph.AddEdge(edge);
            }
        }

        for (var c = 0; c < cliques; c++)
        {
            graph.AddEdge(((c * size) + size - 1, ((c + 1) % cliques) * size));
        }

        return graph;
    }

    private static UndirectedGraph<int, WEdge<int>> RandomGraph(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 40);
        var graph = Graph.CreateUndirected<int, WEdge<int>>();
        foreach (var id in shape.IsolatedFirst)
        {
            graph.AddVertex(id);
        }

        foreach (var (source, target, weight) in shape.Edges)
        {
            graph.AddEdge(new WEdge<int>(source, target, weight));
        }

        for (var id = 0; id < shape.VertexCount; id++)
        {
            graph.AddVertex(id);
        }

        return graph;
    }

    /// <summary>Zachary's karate club (1977), vertices 1 to 34, as in NetworkX's <c>karate_club_graph</c> shifted by one.</summary>
    private static UndirectedGraph<int, Edge<int>> KarateClub() => Graph.CreateUndirected<int>(
    [
        (1, 2), (1, 3), (1, 4), (1, 5), (1, 6), (1, 7), (1, 8), (1, 9), (1, 11), (1, 12), (1, 13), (1, 14), (1, 18), (1, 20), (1, 22), (1, 32),
        (2, 3), (2, 4), (2, 8), (2, 14), (2, 18), (2, 20), (2, 22), (2, 31),
        (3, 4), (3, 8), (3, 9), (3, 10), (3, 14), (3, 28), (3, 29), (3, 33),
        (4, 8), (4, 13), (4, 14),
        (5, 7), (5, 11),
        (6, 7), (6, 11), (6, 17),
        (7, 17),
        (9, 31), (9, 33), (9, 34),
        (10, 34),
        (14, 34),
        (15, 33), (15, 34),
        (16, 33), (16, 34),
        (19, 33), (19, 34),
        (20, 34),
        (21, 33), (21, 34),
        (23, 33), (23, 34),
        (24, 26), (24, 28), (24, 30), (24, 33), (24, 34),
        (25, 26), (25, 28), (25, 32),
        (26, 32),
        (27, 30), (27, 34),
        (28, 34),
        (29, 32), (29, 34),
        (30, 33), (30, 34),
        (31, 33), (31, 34),
        (32, 33), (32, 34),
        (33, 34),
    ]);
}
