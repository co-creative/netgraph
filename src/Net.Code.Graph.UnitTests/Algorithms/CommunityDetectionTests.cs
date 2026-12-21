using Net.Code.Graph.Algorithms.Communities;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class CommunityDetectionTests
{
    private const double Precision = 1e-12;

    private readonly record struct Weighted(string Source, string Target, double Weight) : IEdge<string>;

    public static List<string> AlgorithmData() => ["louvain", "leiden", "label-propagation"];

    public static List<int> SeedData()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 150; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    // ---------- Modularity, checked against values worked out by hand with the NetworkX convention ----------

    [Test]
    public async Task Modularity_of_two_triangles_split_at_the_bridge_is_five_fourteenths()
    {
        var graph = TwoTriangles();

        var modularity = graph.Modularity([["a", "b", "c"], ["d", "e", "f"]]);

        await Assert.That(modularity).IsEqualTo(5d / 14d).Within(Precision);
    }

    [Test]
    public async Task Modularity_of_the_partition_with_one_community_is_zero()
    {
        var graph = TwoTriangles();

        await Assert.That(graph.Modularity([graph.Vertices])).IsEqualTo(0d).Within(Precision);
        await Assert.That(graph.Modularity(_ => 0)).IsEqualTo(0d).Within(Precision);
    }

    [Test]
    public async Task Self_loop_counts_once_inside_a_community_and_twice_in_the_degree()
    {
        // m = 2, degree(a) = 1 + 2 = 3, degree(b) = 1: Q = (1/2 − 9/16) + (0 − 1/16).
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("a", "a")]);

        await Assert.That(graph.Modularity([["a"], ["b"]])).IsEqualTo(-0.125d).Within(Precision);
        await Assert.That(graph.Modularity([["a", "b"]])).IsEqualTo(0d).Within(Precision);
    }

    [Test]
    public async Task Weighted_modularity_uses_edge_weights()
    {
        // m = 3, degrees a = 2, b = 3, c = 1: Q = 2/3 − (5/6)² − (1/6)² = −1/18.
        var graph = Graph.CreateUndirected<string, Weighted>([new("a", "b", 2d), new("b", "c", 1d)]);

        await Assert.That(graph.Modularity([["a", "b"], ["c"]], edge => edge.Weight)).IsEqualTo(-1d / 18d).Within(Precision);
        await Assert.That(graph.Modularity(vertex => vertex == "c" ? 1 : 0, edge => edge.Weight)).IsEqualTo(-1d / 18d).Within(Precision);
    }

    [Test]
    public async Task Resolution_scales_the_expected_weight()
    {
        // Q = 2 · (3/7 − γ · (7/14)²).
        var graph = TwoTriangles();

        await Assert.That(graph.Modularity([["a", "b", "c"], ["d", "e", "f"]], resolution: 0.5d)).IsEqualTo((6d / 7d) - 0.25d).Within(Precision);
    }

    [Test]
    public async Task Modularity_of_a_graph_without_edge_weight_is_zero()
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertices(["a", "b"]);

        await Assert.That(graph.Modularity([["a"], ["b"]])).IsEqualTo(0d);
        await Assert.That(Graph.CreateUndirected<string>().Modularity([])).IsEqualTo(0d);
    }

    [Test]
    public async Task Modularity_accepts_empty_communities()
    {
        var graph = TwoTriangles();

        await Assert.That(graph.Modularity([["a", "b", "c"], [], ["d", "e", "f"]])).IsEqualTo(5d / 14d).Within(Precision);
    }

    [Test]
    public async Task Modularity_rejects_a_partition_that_misses_a_vertex()
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() => TwoTriangles().Modularity([["a", "b", "c"], ["d", "e"]]));
        await Assert.That(exception.ParamName).IsEqualTo("communities");
    }

    [Test]
    public async Task Modularity_rejects_a_vertex_in_two_communities()
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() => TwoTriangles().Modularity([["a", "b", "c"], ["c", "d", "e", "f"]]));
        await Assert.That(exception.ParamName).IsEqualTo("communities");
    }

    [Test]
    public async Task Modularity_rejects_an_unknown_vertex()
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() => TwoTriangles().Modularity([["a", "b", "c", "x"], ["d", "e", "f"]]));
        await Assert.That(exception.ParamName).IsEqualTo("communities");
    }

    [Test]
    public async Task Modularity_rejects_a_null_community()
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() => TwoTriangles().Modularity([["a", "b", "c", "d", "e", "f"], null!]));
        await Assert.That(exception.ParamName).IsEqualTo("communities");
    }

    // ---------- Detection ----------

    [Test]
    [MethodDataSource(nameof(AlgorithmData))]
    public async Task Two_cliques_joined_by_one_edge_are_two_communities(string algorithm)
    {
        var graph = Graph.CreateUndirected<int>([.. Clique(0, 5), .. Clique(5, 5), (4, 5)]);

        var result = Detect(graph, algorithm);

        await Assert.That(result.Count).IsEqualTo(2);
        await Assert.That(result.Communities[0]).IsEquivalentTo([0, 1, 2, 3, 4], CollectionOrdering.Matching);
        await Assert.That(result.Communities[1]).IsEquivalentTo([5, 6, 7, 8, 9], CollectionOrdering.Matching);
        await Assert.That(result.CommunityOf(0)).IsEqualTo(0);
        await Assert.That(result.CommunityOf(9)).IsEqualTo(1);
    }

    [Test]
    [Arguments("louvain")]
    [Arguments("leiden")]
    public async Task Karate_club_has_a_modularity_close_to_the_optimum(string algorithm)
    {
        var graph = KarateClub();
        await Assert.That(graph.VertexCount).IsEqualTo(34);
        await Assert.That(graph.EdgeCount).IsEqualTo(78);

        var result = Detect(graph, algorithm);

        // The best partition of Zachary's karate club has modularity 0.4198 with four communities.
        await Assert.That(result.Modularity >= 0.41).IsTrue().Because($"modularity {result.Modularity}");
        await Assert.That(result.Count).IsBetween(3, 4).Inclusive();
        await Assert.That(graph.Modularity(result.Communities)).IsEqualTo(result.Modularity).Within(Precision);
    }

    [Test]
    [Arguments("louvain")]
    [Arguments("leiden")]
    public async Task Karate_club_stays_near_the_optimum_for_many_seeds(string algorithm)
    {
        var graph = KarateClub();

        // A shuffled order can end in a local optimum a little below the best; on average it stays close.
        var modularities = Enumerable.Range(0, 20).Select(seed => Detect(graph, algorithm, seed).Modularity).ToList();
        foreach (var modularity in modularities)
        {
            await Assert.That(modularity >= 0.37).IsTrue().Because($"modularity {modularity}");
        }
        await Assert.That(modularities.Average() >= 0.40).IsTrue().Because($"average modularity {modularities.Average()}");
    }

    [Test]
    [Arguments("louvain")]
    [Arguments("leiden")]
    public async Task Ring_of_cliques_gives_one_community_per_clique(string algorithm)
    {
        var graph = RingOfCliques(cliques: 8, size: 5);

        var result = Detect(graph, algorithm);

        await Assert.That(result.Count).IsEqualTo(8);
        for (var c = 0; c < 8; c++)
        {
            await Assert.That(result.Communities[c]).IsEquivalentTo(Enumerable.Range(c * 5, 5), CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("louvain")]
    [Arguments("leiden")]
    public async Task Higher_resolution_resolves_cliques_that_modularity_merges(string algorithm)
    {
        // With 30 cliques of five, merging two neighbors raises modularity at γ = 1 (the resolution limit), but not at γ = 2.
        var graph = RingOfCliques(cliques: 30, size: 5);

        var coarse = Detect(graph, algorithm, resolution: 1d);
        var fine = Detect(graph, algorithm, resolution: 2d);

        await Assert.That(coarse.Count < 30).IsTrue().Because($"{coarse.Count} communities at resolution 1");
        await Assert.That(fine.Count).IsEqualTo(30);
    }

    [Test]
    [Arguments("louvain")]
    [Arguments("leiden")]
    public async Task Resolution_zero_puts_each_connected_component_in_one_community(string algorithm)
    {
        var graph = TwoTriangles();
        graph.AddEdge(("x", "y"));

        var result = Detect(graph, algorithm, resolution: 0d);

        await Assert.That(result.Count).IsEqualTo(2);
        await Assert.That(result.Communities[0]).IsEquivalentTo(["a", "b", "c", "d", "e", "f"], CollectionOrdering.Matching);
        await Assert.That(result.Communities[1]).IsEquivalentTo(["x", "y"], CollectionOrdering.Matching);
    }

    [Test]
    [MethodDataSource(nameof(AlgorithmData))]
    public async Task Empty_graph_has_no_communities(string algorithm)
    {
        var result = Detect(Graph.CreateUndirected<string>(), algorithm);

        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.Communities).IsEmpty();
        await Assert.That(result.Modularity).IsEqualTo(0d);
    }

    [Test]
    [MethodDataSource(nameof(AlgorithmData))]
    public async Task Isolated_vertices_are_communities_of_their_own(string algorithm)
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertices(["a", "b", "c"]);

        var result = Detect(graph, algorithm);

        await SequenceAssert.AreEqual<string>([["a"], ["b"], ["c"]], result.Communities);
        await Assert.That(result.Modularity).IsEqualTo(0d);
    }

    [Test]
    [Arguments("louvain")]
    [Arguments("leiden")]
    public async Task Isolated_vertices_stay_alone_next_to_communities(string algorithm)
    {
        var graph = TwoTriangles();
        graph.AddVertex("z");

        var result = Detect(graph, algorithm);

        await Assert.That(result.Count).IsEqualTo(3);
        await Assert.That(result.Communities[2]).IsEquivalentTo(["z"], CollectionOrdering.Matching);
        await Assert.That(result.Modularity).IsEqualTo(5d / 14d).Within(Precision);
    }

    [Test]
    [MethodDataSource(nameof(AlgorithmData))]
    public async Task Zero_weight_edges_do_not_join_communities(string algorithm)
    {
        var graph = Graph.CreateUndirected<string, Weighted>(
            [new("a", "b", 1d), new("b", "c", 1d), new("a", "c", 1d), new("c", "d", 0d), new("d", "e", 0d)]);

        var result = Detect(graph, algorithm, weight: edge => edge.Weight);

        await Assert.That(result.Communities[0]).IsEquivalentTo(["a", "b", "c"], CollectionOrdering.Matching);
        await Assert.That(result.Count).IsEqualTo(3);
    }

    [Test]
    [MethodDataSource(nameof(AlgorithmData))]
    public async Task Heavy_edges_decide_the_communities(string algorithm)
    {
        // A four-cycle whose heavy edges pair a with b and c with d.
        var graph = Graph.CreateUndirected<string, Weighted>(
            [new("a", "b", 10d), new("b", "c", 1d), new("c", "d", 10d), new("d", "a", 1d)]);

        var result = Detect(graph, algorithm, weight: edge => edge.Weight);

        await SequenceAssert.AreEqual<string>([["a", "b"], ["c", "d"]], result.Communities);
        await Assert.That(result.Modularity).IsEqualTo(graph.Modularity(result.Communities, edge => edge.Weight)).Within(Precision);
    }

    [Test]
    [MethodDataSource(nameof(AlgorithmData))]
    public async Task Same_seed_gives_the_same_partition(string algorithm)
    {
        var graph = KarateClub();

        var first = Detect(graph, algorithm, seed: 42);
        var second = Detect(graph, algorithm, seed: 42);
        var unseeded = Detect(graph, algorithm);
        var unseededAgain = Detect(graph, algorithm);

        await Assert.That(second.Communities).IsEquivalentTo(first.Communities, CollectionOrdering.Matching);
        await Assert.That(second.Modularity).IsEqualTo(first.Modularity);
        await Assert.That(unseededAgain.Communities).IsEquivalentTo(unseeded.Communities, CollectionOrdering.Matching);
    }

    [Test]
    [MethodDataSource(nameof(AlgorithmData))]
    public async Task Communities_are_numbered_by_first_vertex_and_list_vertices_in_insertion_order(string algorithm)
    {
        var graph = KarateClub();

        var result = Detect(graph, algorithm, seed: 7);

        var order = graph.Vertices.Select((vertex, index) => (vertex, index)).ToDictionary(pair => pair.vertex, pair => pair.index);
        var firsts = result.Communities.Select(community => order[community[0]]).ToList();
        await Assert.That(firsts).IsEquivalentTo(firsts.Order(), CollectionOrdering.Matching);
        foreach (var community in result.Communities)
        {
            await Assert.That(community).IsEquivalentTo(community.OrderBy(vertex => order[vertex]), CollectionOrdering.Matching);
        }
        await Assert.That(result.CommunityOf(graph.Vertices[0])).IsEqualTo(0);
    }

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Every_algorithm_returns_a_partition_whose_modularity_it_reports(int seed)
    {
        var graph = RandomGraph(seed);

        foreach (var algorithm in new[] { "louvain", "leiden", "label-propagation" })
        {
            foreach (var runSeed in new int?[] { null, seed })
            {
                var result = Detect(graph, algorithm, runSeed, weight: edge => edge.Weight);
                await AssertPartition(graph, result);
                await Assert.That(result.Modularity).IsEqualTo(graph.Modularity(result.Communities, edge => edge.Weight)).Within(1e-9);
            }
        }
    }

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Every_Leiden_community_is_connected(int seed)
    {
        var graph = RandomGraph(seed);

        foreach (var runSeed in new int?[] { null, seed })
        {
            await AssertConnected(graph, graph.Leiden(seed: runSeed));
            await AssertConnected(graph, graph.Leiden(edge => edge.Weight, resolution: 0.5d + (seed % 4), seed: runSeed));
        }
    }

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Leiden_and_Louvain_never_report_a_negative_modularity_on_a_graph_with_edges(int seed)
    {
        var graph = RandomGraph(seed);

        await Assert.That(graph.Louvain().Modularity >= -Precision).IsTrue();
        await Assert.That(graph.Leiden().Modularity >= -Precision).IsTrue();
    }

    [Test]
    public async Task Leiden_is_at_least_as_good_as_the_singletons_on_karate_for_every_theta()
    {
        var graph = KarateClub();

        foreach (var theta in new[] { 1e-6, 0.01, 0.1, 1d })
        {
            var result = graph.Leiden(theta: theta, seed: 3);
            await Assert.That(result.Modularity > 0.35).IsTrue().Because($"theta {theta}: {result.Modularity}");
            await AssertConnected(graph, result);
        }
    }

    [Test]
    public async Task Label_propagation_stops_after_max_iterations()
    {
        var result = KarateClub().LabelPropagation(maxIterations: 1);

        await Assert.That(result.Count >= 1).IsTrue();
    }

    [Test]
    public async Task Facade_exposes_community_detection()
    {
        var graph = Graph.CreateUndirected<int>([.. Clique(0, 4), .. Clique(4, 4), (3, 4)]);
        var communities = graph.Algorithms().Communities();

        await Assert.That(communities.Louvain().Count).IsEqualTo(2);
        await Assert.That(communities.Louvain(_ => 1d, seed: 1).Count).IsEqualTo(2);
        await Assert.That(communities.Leiden().Count).IsEqualTo(2);
        await Assert.That(communities.Leiden(_ => 1d, theta: 0.1d).Count).IsEqualTo(2);
        await Assert.That(communities.LabelPropagation().Count).IsEqualTo(2);
        await Assert.That(communities.LabelPropagation(_ => 1d, seed: 2).Count).IsEqualTo(2);
        var split = communities.Louvain();
        await Assert.That(communities.Modularity(split.Communities)).IsEqualTo(split.Modularity).Within(Precision);
        await Assert.That(communities.Modularity(split.Communities, _ => 1d)).IsEqualTo(split.Modularity).Within(Precision);
        await Assert.That(communities.Modularity(vertex => vertex / 4)).IsEqualTo(split.Modularity).Within(Precision);
        await Assert.That(communities.Modularity(vertex => vertex / 4, _ => 1d)).IsEqualTo(split.Modularity).Within(Precision);
    }

    [Test]
    public async Task Works_with_record_struct_and_class_vertices()
    {
        var cells = Graph.CreateUndirected<Cell>([.. Clique(0, 4).Select(e => (new Cell(e.Item1, 0), new Cell(e.Item2, 0))), (new Cell(3, 0), new Cell(4, 0)), .. Clique(4, 4).Select(e => (new Cell(e.Item1, 0), new Cell(e.Item2, 0)))]);
        await Assert.That(cells.Leiden().Count).IsEqualTo(2);

        var nodes = Graph.CreateUndirected<Node>(NodeNameComparer.Instance);
        foreach (var (source, target) in Clique(0, 4).Concat(Clique(4, 4)).Append((3, 4)))
        {
            nodes.AddEdge((new Node($"n{source}"), new Node($"N{target}")));
        }

        var result = nodes.Louvain();
        await Assert.That(result.Count).IsEqualTo(2);
        await Assert.That(result.CommunityOf(new Node("n7"))).IsEqualTo(1);
    }

    // ---------- Result contract ----------

    [Test]
    public async Task Community_of_an_unknown_vertex_throws_and_try_returns_false()
    {
        var result = TwoTriangles().Louvain();

        Assert.ThrowsExactly<KeyNotFoundException>(() => result.CommunityOf("x"));
        await Assert.That(result.TryGetCommunityOf("x", out _)).IsFalse();
        await Assert.That(result.TryGetCommunityOf("e", out var community)).IsTrue();
        await Assert.That(community).IsEqualTo(1);
        Assert.ThrowsExactly<ArgumentNullException>(() => result.CommunityOf(null!));
    }

    [Test]
    public async Task Communities_cannot_be_changed_through_a_cast()
    {
        var result = TwoTriangles().Leiden();

        await Assert.That(result.Communities is IList<IReadOnlyList<string>> { IsReadOnly: false }).IsFalse();
        foreach (var community in result.Communities)
        {
            await Assert.That(community is IList<string> { IsReadOnly: false }).IsFalse();
        }
    }

    // ---------- Cancellation and validation ----------

    [Test]
    [MethodDataSource(nameof(AlgorithmData))]
    public async Task Pre_cancelled_token_throws(string algorithm)
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        await Assert.That(() => Detect(TwoTriangles(), algorithm, cancellationToken: source.Token)).Throws<OperationCanceledException>();
        await Assert.That(() => Detect(Graph.CreateUndirected<string>(), algorithm, cancellationToken: source.Token)).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Arguments_are_validated()
    {
        var graph = TwoTriangles();
        IReadOnlyUndirectedGraph<string, Edge<string>> none = null!;

        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => none.Louvain()).ParamName).IsEqualTo("graph");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => none.Leiden()).ParamName).IsEqualTo("graph");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => none.LabelPropagation()).ParamName).IsEqualTo("graph");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => none.Modularity(_ => 0)).ParamName).IsEqualTo("graph");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => graph.Louvain((Func<Edge<string>, double>)null!)).ParamName).IsEqualTo("weight");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => graph.Leiden((Func<Edge<string>, double>)null!)).ParamName).IsEqualTo("weight");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => graph.LabelPropagation((Func<Edge<string>, double>)null!)).ParamName).IsEqualTo("weight");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => graph.Modularity((IEnumerable<IEnumerable<string>>)null!)).ParamName).IsEqualTo("communities");
        await Assert.That(Assert.ThrowsExactly<ArgumentNullException>(() => graph.Modularity((Func<string, int>)null!)).ParamName).IsEqualTo("communityOf");

        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Louvain(resolution: -1d)).ParamName).IsEqualTo("resolution");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Louvain(resolution: double.NaN)).ParamName).IsEqualTo("resolution");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Leiden(resolution: double.PositiveInfinity)).ParamName).IsEqualTo("resolution");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Modularity(_ => 0, resolution: -0.5d)).ParamName).IsEqualTo("resolution");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Leiden(theta: 0d)).ParamName).IsEqualTo("theta");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Leiden(theta: double.NaN)).ParamName).IsEqualTo("theta");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.LabelPropagation(maxIterations: 0)).ParamName).IsEqualTo("maxIterations");

        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Louvain(_ => -1d)).ParamName).IsEqualTo("weight");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Leiden(_ => double.NaN)).ParamName).IsEqualTo("weight");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.LabelPropagation(_ => double.PositiveInfinity)).ParamName).IsEqualTo("weight");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Modularity(_ => 0, _ => -2d)).ParamName).IsEqualTo("weight");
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

    private static async Task AssertPartition<TVertex, TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph, CommunityResult<TVertex> result)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var seen = new HashSet<TVertex>(graph.VertexComparer);
        for (var c = 0; c < result.Count; c++)
        {
            await Assert.That(result.Communities[c]).IsNotEmpty();
            foreach (var vertex in result.Communities[c])
            {
                await Assert.That(seen.Add(vertex)).IsTrue();
                await Assert.That(result.CommunityOf(vertex)).IsEqualTo(c);
            }
        }

        await Assert.That(seen.Count).IsEqualTo(graph.VertexCount);
    }

    private static async Task AssertConnected<TVertex, TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph, CommunityResult<TVertex> result)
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

            await Assert.That(members.SetEquals(reached)).IsTrue().Because($"community {{{string.Join(", ", community)}}} is not connected");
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
