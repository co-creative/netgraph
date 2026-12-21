namespace Net.Code.Graph.UnitTests.Generators;

public sealed class GraphGeneratorsTests
{
    [Test]
    [Arguments(0, 0)]
    [Arguments(1, 0)]
    [Arguments(2, 1)]
    [Arguments(5, 4)]
    public async Task Path_has_n_minus_one_edges_in_a_line(int vertexCount, int edgeCount)
    {
        var graph = GraphGenerators.Path(vertexCount);

        await AssertVertices(graph.Vertices, vertexCount);
        await Assert.That(graph.EdgeCount).IsEqualTo(edgeCount);
        foreach (var edge in graph.Edges)
        {
            await Assert.That(edge.Target).IsEqualTo(edge.Source + 1);
        }
    }

    [Test]
    public async Task Directed_path_points_from_each_vertex_to_the_next()
    {
        var graph = GraphGenerators.DirectedPath(4);

        await AssertVertices(graph.Vertices, 4);
        await Assert.That(graph.Edges).IsEquivalentTo((Edge<int>[])[new(0, 1), new(1, 2), new(2, 3)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Cycle_gives_every_vertex_degree_two()
    {
        var graph = GraphGenerators.Cycle(6);

        await AssertVertices(graph.Vertices, 6);
        await Assert.That(graph.EdgeCount).IsEqualTo(6);
        foreach (var degree in graph.Degrees().Values)
        {
            await Assert.That(degree).IsEqualTo(2);
        }
        await Assert.That(graph.ConnectedComponents().ComponentCount).IsEqualTo(1);
    }

    [Test]
    public async Task Directed_cycle_gives_every_vertex_one_edge_in_and_one_out()
    {
        var graph = GraphGenerators.DirectedCycle(5);

        await Assert.That(graph.EdgeCount).IsEqualTo(5);
        foreach (var degree in graph.InDegrees().Values)
        {
            await Assert.That(degree).IsEqualTo(1);
        }
        foreach (var degree in graph.OutDegrees().Values)
        {
            await Assert.That(degree).IsEqualTo(1);
        }
        await Assert.That(graph.StronglyConnectedComponents().ComponentCount).IsEqualTo(1);
    }

    [Test]
    public async Task Directed_cycle_of_two_vertices_is_one_edge_each_way()
    {
        var graph = GraphGenerators.DirectedCycle(2);

        await Assert.That(graph.Edges).IsEquivalentTo((Edge<int>[])[new(0, 1), new(1, 0)], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(7)]
    public async Task Complete_joins_every_pair_once(int vertexCount)
    {
        var graph = GraphGenerators.Complete(vertexCount);

        await AssertVertices(graph.Vertices, vertexCount);
        await Assert.That(graph.EdgeCount).IsEqualTo(vertexCount * (vertexCount - 1) / 2);
        await AssertSimple(graph.Edges);
        foreach (var degree in graph.Degrees().Values)
        {
            await Assert.That(degree).IsEqualTo(vertexCount - 1);
        }
    }

    [Test]
    public async Task Star_joins_the_center_to_every_other_vertex()
    {
        var graph = GraphGenerators.Star(5);

        await AssertVertices(graph.Vertices, 5);
        await Assert.That(graph.EdgeCount).IsEqualTo(4);
        await Assert.That(graph.Degree(0)).IsEqualTo(4);
        foreach (var leaf in Enumerable.Range(1, 4))
        {
            await Assert.That(graph.Degree(leaf)).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Grid_numbers_vertices_row_by_row_and_joins_neighbors()
    {
        var graph = GraphGenerators.Grid(3, 4);

        await AssertVertices(graph.Vertices, 12);
        await Assert.That(graph.EdgeCount).IsEqualTo((3 * 3) + (4 * 2));
        var degrees = graph.Degrees();
        foreach (var corner in new[] { 0, 3, 8, 11 })
        {
            await Assert.That(degrees[corner]).IsEqualTo(2);
        }
        await Assert.That(degrees[1]).IsEqualTo(3);
        await Assert.That(degrees[5]).IsEqualTo(4);
        await Assert.That(graph.Edges).Contains(new Edge<int>(5, 6));
        await Assert.That(graph.Edges).Contains(new Edge<int>(5, 9));
    }

    [Test]
    [Arguments(0, 4)]
    [Arguments(1, 1)]
    [Arguments(1, 5)]
    public async Task Thin_grids_are_empty_or_paths(int rows, int columns)
    {
        var graph = GraphGenerators.Grid(rows, columns);

        await AssertVertices(graph.Vertices, rows * columns);
        await Assert.That(graph.EdgeCount).IsEqualTo(Math.Max((rows * columns) - 1, 0));
    }

    [Test]
    public async Task Complete_bipartite_joins_each_side_only_to_the_other()
    {
        var graph = GraphGenerators.CompleteBipartite(2, 3);

        await AssertVertices(graph.Vertices, 5);
        await Assert.That(graph.EdgeCount).IsEqualTo(6);
        foreach (var edge in graph.Edges)
        {
            await Assert.That(edge.Source).IsBetween(0, 1).Inclusive();
            await Assert.That(edge.Target).IsBetween(2, 4).Inclusive();
        }
    }

    [Test]
    [Arguments(2, 0, 1)]
    [Arguments(2, 3, 15)]
    [Arguments(3, 2, 13)]
    [Arguments(1, 4, 5)]
    public async Task Balanced_tree_has_the_expected_size_and_is_a_tree(int branchingFactor, int height, int vertexCount)
    {
        var graph = GraphGenerators.BalancedTree(branchingFactor, height);

        await AssertVertices(graph.Vertices, vertexCount);
        await Assert.That(graph.EdgeCount).IsEqualTo(vertexCount - 1);
        await Assert.That(graph.ConnectedComponents().ComponentCount).IsEqualTo(1);
        foreach (var edge in graph.Edges)
        {
            await Assert.That(edge.Source).IsEqualTo((edge.Target - 1) / branchingFactor);
        }
    }

    [Test]
    public async Task Erdos_renyi_with_probability_zero_has_every_vertex_and_no_edges()
    {
        var graph = GraphGenerators.ErdosRenyi(10, 0, seed: 1);

        await AssertVertices(graph.Vertices, 10);
        await Assert.That(graph.EdgeCount).IsEqualTo(0);
    }

    [Test]
    public async Task Erdos_renyi_with_probability_one_is_complete()
    {
        var graph = GraphGenerators.ErdosRenyi(9, 1, seed: 1);

        await Assert.That(graph.EdgeCount).IsEqualTo(36);
        await Assert.That(graph.Edges.ToHashSet()).IsEquivalentTo(GraphGenerators.Complete(9).Edges.ToHashSet(), CollectionOrdering.Any);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task Erdos_renyi_without_pairs_has_no_edges(int vertexCount)
    {
        var graph = GraphGenerators.ErdosRenyi(vertexCount, 0.5, seed: 3);

        await AssertVertices(graph.Vertices, vertexCount);
        await Assert.That(graph.EdgeCount).IsEqualTo(0);
    }

    [Test]
    public async Task Erdos_renyi_edge_count_is_close_to_its_expectation()
    {
        const int vertexCount = 2000;
        const double probability = 0.01;
        var expected = probability * vertexCount * (vertexCount - 1) / 2;
        var deviation = Math.Sqrt(expected * (1 - probability));

        var graph = GraphGenerators.ErdosRenyi(vertexCount, probability, seed: 42);

        await AssertVertices(graph.Vertices, vertexCount);
        await AssertSimple(graph.Edges);
        foreach (var edge in graph.Edges)
        {
            await Assert.That(edge.Source < edge.Target).IsTrue();
        }
        await Assert.That((double)graph.EdgeCount).IsBetween(expected - (6 * deviation), expected + (6 * deviation)).Inclusive();
    }

    [Test]
    public async Task Erdos_renyi_with_a_tiny_probability_has_no_edges_on_a_small_graph()
    {
        var graph = GraphGenerators.ErdosRenyi(100, 1e-300, seed: 5);

        await Assert.That(graph.EdgeCount).IsEqualTo(0);
    }

    [Test]
    public async Task The_same_seed_gives_the_same_graph()
    {
        await Assert.That(GraphGenerators.ErdosRenyi(200, 0.05, 7).Edges).IsEquivalentTo(GraphGenerators.ErdosRenyi(200, 0.05, 7).Edges, CollectionOrdering.Matching);
        await Assert.That(GraphGenerators.RandomDirected(200, 0.05, 7).Edges).IsEquivalentTo(GraphGenerators.RandomDirected(200, 0.05, 7).Edges, CollectionOrdering.Matching);
        await Assert.That(GraphGenerators.RandomDag(200, 0.05, 7).Edges).IsEquivalentTo(GraphGenerators.RandomDag(200, 0.05, 7).Edges, CollectionOrdering.Matching);
        await Assert.That(GraphGenerators.BarabasiAlbert(200, 3, 7).Edges).IsEquivalentTo(GraphGenerators.BarabasiAlbert(200, 3, 7).Edges, CollectionOrdering.Matching);
        await Assert.That(GraphGenerators.WattsStrogatz(200, 4, 0.3, 7).Edges).IsEquivalentTo(GraphGenerators.WattsStrogatz(200, 4, 0.3, 7).Edges, CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_seed_gives_the_same_graph_on_every_machine()
    {
        // Pinned output: a change here means that seeded graphs changed for every user.
        await Assert.That(string.Join(" ", GraphGenerators.ErdosRenyi(6, 0.4, seed: 1).Edges)).IsEqualTo("(0, 1) (0, 2) (0, 3) (0, 4) (3, 4) (1, 5) (2, 5)");
        await Assert.That(string.Join(" ", GraphGenerators.RandomDirected(4, 0.4, seed: 1).Edges)).IsEqualTo("(0, 1) (0, 2) (1, 0) (2, 0) (3, 0) (3, 2)");
        await Assert.That(string.Join(" ", GraphGenerators.BarabasiAlbert(6, 2, seed: 1).Edges)).IsEqualTo("(0, 1) (0, 2) (3, 0) (3, 1) (4, 1) (4, 3) (5, 3) (5, 0)");
        await Assert.That(string.Join(" ", GraphGenerators.WattsStrogatz(6, 2, 0.5, seed: 1).Edges)).IsEqualTo("(0, 2) (1, 2) (2, 3) (3, 5) (4, 3) (5, 1)");
    }

    [Test]
    public async Task Different_seeds_give_different_graphs()
    {
        await Assert.That(GraphGenerators.ErdosRenyi(200, 0.05, 2).Edges).IsNotEquivalentTo(GraphGenerators.ErdosRenyi(200, 0.05, 1).Edges, CollectionOrdering.Matching);
        await Assert.That(GraphGenerators.RandomDirected(200, 0.05, 2).Edges).IsNotEquivalentTo(GraphGenerators.RandomDirected(200, 0.05, 1).Edges, CollectionOrdering.Matching);
        await Assert.That(GraphGenerators.BarabasiAlbert(200, 3, 2).Edges).IsNotEquivalentTo(GraphGenerators.BarabasiAlbert(200, 3, 1).Edges, CollectionOrdering.Matching);
        await Assert.That(GraphGenerators.WattsStrogatz(200, 4, 0.3, 2).Edges).IsNotEquivalentTo(GraphGenerators.WattsStrogatz(200, 4, 0.3, 1).Edges, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Random_directed_with_probability_one_has_every_ordered_pair()
    {
        var graph = GraphGenerators.RandomDirected(5, 1, seed: 0);

        await Assert.That(graph.EdgeCount).IsEqualTo(20);
        await AssertSimpleDirected(graph.Edges);
    }

    [Test]
    public async Task Random_directed_edge_count_is_close_to_its_expectation()
    {
        const int vertexCount = 1000;
        const double probability = 0.02;
        var expected = probability * vertexCount * (vertexCount - 1);
        var deviation = Math.Sqrt(expected * (1 - probability));

        var graph = GraphGenerators.RandomDirected(vertexCount, probability, seed: 11);

        await AssertVertices(graph.Vertices, vertexCount);
        await AssertSimpleDirected(graph.Edges);
        await Assert.That((double)graph.EdgeCount).IsBetween(expected - (6 * deviation), expected + (6 * deviation)).Inclusive();
    }

    [Test]
    public async Task Random_dag_is_acyclic_and_points_forward()
    {
        var graph = GraphGenerators.RandomDag(300, 0.1, seed: 13);

        await AssertVertices(graph.Vertices, 300);
        await Assert.That(graph.EdgeCount > 0).IsTrue();
        foreach (var edge in graph.Edges)
        {
            await Assert.That(edge.Source < edge.Target).IsTrue();
        }
        await Assert.That(graph.TopologicalSort().HasCycle).IsFalse();
    }

    [Test]
    public async Task Random_dag_with_probability_one_has_every_forward_edge()
    {
        var graph = GraphGenerators.RandomDag(6, 1, seed: 0);

        await Assert.That(graph.EdgeCount).IsEqualTo(15);
        await Assert.That(graph.TopologicalSort().HasCycle).IsFalse();
    }

    [Test]
    [Arguments(2, 1)]
    [Arguments(10, 1)]
    [Arguments(10, 3)]
    [Arguments(500, 5)]
    public async Task Barabasi_albert_has_m_times_n_minus_m_edges_and_is_connected(int vertexCount, int edgesPerVertex)
    {
        var graph = GraphGenerators.BarabasiAlbert(vertexCount, edgesPerVertex, seed: 17);

        await AssertVertices(graph.Vertices, vertexCount);
        await Assert.That(graph.EdgeCount).IsEqualTo(edgesPerVertex * (vertexCount - edgesPerVertex));
        await AssertSimple(graph.Edges);
        await Assert.That(graph.ConnectedComponents().ComponentCount).IsEqualTo(1);
        var degrees = graph.Degrees();
        foreach (var vertex in Enumerable.Range(edgesPerVertex + 1, vertexCount - edgesPerVertex - 1))
        {
            await Assert.That(degrees[vertex] >= edgesPerVertex).IsTrue();
        }
    }

    [Test]
    public async Task Barabasi_albert_grows_hubs()
    {
        var graph = GraphGenerators.BarabasiAlbert(2000, 2, seed: 19);

        await Assert.That(graph.Degrees().Values.Max() > 40).IsTrue();
    }

    [Test]
    public async Task Watts_strogatz_without_rewiring_is_a_ring_lattice()
    {
        var graph = GraphGenerators.WattsStrogatz(10, 4, 0, seed: 23);

        await AssertVertices(graph.Vertices, 10);
        await Assert.That(graph.EdgeCount).IsEqualTo(20);
        foreach (var degree in graph.Degrees().Values)
        {
            await Assert.That(degree).IsEqualTo(4);
        }
        foreach (var edge in graph.Edges)
        {
            await Assert.That(new[] { 1, 2 }).Contains((edge.Target - edge.Source + 10) % 10);
        }
    }

    [Test]
    [Arguments(0.2)]
    [Arguments(1)]
    public async Task Watts_strogatz_keeps_its_edge_count_and_stays_simple(double rewiringProbability)
    {
        var graph = GraphGenerators.WattsStrogatz(300, 6, rewiringProbability, seed: 29);

        await Assert.That(graph.EdgeCount).IsEqualTo(900);
        await AssertSimple(graph.Edges);
        await Assert.That(graph.Degrees().Values.Sum()).IsEqualTo(6 * 300);
    }

    [Test]
    public async Task Watts_strogatz_with_rewiring_changes_some_edges()
    {
        var ring = GraphGenerators.WattsStrogatz(100, 4, 0, seed: 31).Edges.ToHashSet();
        var rewired = GraphGenerators.WattsStrogatz(100, 4, 0.5, seed: 31).Edges;

        await Assert.That(rewired).Contains(edge => !ring.Contains(edge));
    }

    [Test]
    public async Task Watts_strogatz_on_a_dense_ring_terminates()
    {
        var graph = GraphGenerators.WattsStrogatz(5, 4, 1, seed: 37);

        await Assert.That(graph.EdgeCount).IsEqualTo(10);
        await AssertSimple(graph.Edges);
    }

    [Test]
    public async Task Watts_strogatz_with_no_neighbors_has_no_edges()
    {
        await Assert.That(GraphGenerators.WattsStrogatz(0, 0, 0.5, seed: 1).VertexCount).IsEqualTo(0);
        await Assert.That(GraphGenerators.WattsStrogatz(4, 0, 0.5, seed: 1).EdgeCount).IsEqualTo(0);
    }

    [Test]
    public async Task Without_a_seed_the_random_generators_still_build_valid_graphs()
    {
        await Assert.That(GraphGenerators.ErdosRenyi(30, 0.2).VertexCount).IsEqualTo(30);
        await Assert.That(GraphGenerators.BarabasiAlbert(30, 3).EdgeCount).IsEqualTo(27 * 3);
        await Assert.That(GraphGenerators.WattsStrogatz(30, 4, 0.2).EdgeCount).IsEqualTo(60);
        await Assert.That(GraphGenerators.RandomDag(30, 0.3).TopologicalSort().HasCycle).IsFalse();
    }

    public static IEnumerable<(string, Action)> InvalidArguments() =>
    [
        ( "vertexCount", () => GraphGenerators.Path(-1) ),
        ( "vertexCount", () => GraphGenerators.DirectedPath(-1) ),
        ( "vertexCount", () => GraphGenerators.Cycle(2) ),
        ( "vertexCount", () => GraphGenerators.DirectedCycle(1) ),
        ( "vertexCount", () => GraphGenerators.Complete(-1) ),
        ( "vertexCount", () => GraphGenerators.Complete(70_000) ),
        ( "vertexCount", () => GraphGenerators.Star(-1) ),
        ( "rows", () => GraphGenerators.Grid(-1, 3) ),
        ( "columns", () => GraphGenerators.Grid(3, -1) ),
        ( "rows", () => GraphGenerators.Grid(100_000, 100_000) ),
        ( "leftCount", () => GraphGenerators.CompleteBipartite(-1, 3) ),
        ( "rightCount", () => GraphGenerators.CompleteBipartite(3, -1) ),
        ( "branchingFactor", () => GraphGenerators.BalancedTree(0, 3) ),
        ( "height", () => GraphGenerators.BalancedTree(2, -1) ),
        ( "height", () => GraphGenerators.BalancedTree(2, 40) ),
        ( "vertexCount", () => GraphGenerators.ErdosRenyi(-1, 0.5) ),
        ( "edgeProbability", () => GraphGenerators.ErdosRenyi(10, -0.1) ),
        ( "edgeProbability", () => GraphGenerators.ErdosRenyi(10, 1.1) ),
        ( "edgeProbability", () => GraphGenerators.ErdosRenyi(10, double.NaN) ),
        ( "edgeProbability", () => GraphGenerators.RandomDirected(10, double.NaN) ),
        ( "edgeProbability", () => GraphGenerators.RandomDag(10, 2) ),
        ( "vertexCount", () => GraphGenerators.RandomDag(-1, 0.5) ),
        ( "vertexCount", () => GraphGenerators.ErdosRenyi(100_000, 0.5) ),
        ( "vertexCount", () => GraphGenerators.RandomDirected(100_000, 0.5) ),
        ( "edgesPerVertex", () => GraphGenerators.BarabasiAlbert(10, 0) ),
        ( "vertexCount", () => GraphGenerators.BarabasiAlbert(3, 3) ),
        ( "vertexCount", () => GraphGenerators.WattsStrogatz(-1, 0, 0.5) ),
        ( "nearestNeighbors", () => GraphGenerators.WattsStrogatz(10, -2, 0.5) ),
        ( "nearestNeighbors", () => GraphGenerators.WattsStrogatz(10, 3, 0.5) ),
        ( "nearestNeighbors", () => GraphGenerators.WattsStrogatz(10, 10, 0.5) ),
        ( "rewiringProbability", () => GraphGenerators.WattsStrogatz(10, 4, double.NaN) ),
        ( "rewiringProbability", () => GraphGenerators.WattsStrogatz(10, 4, 1.5) ),
    ];

    [Test]
    [MethodDataSource(nameof(InvalidArguments))]
    public async Task Invalid_arguments_throw_argument_out_of_range(string parameter, Action generate)
    {
        var exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(generate);
        await Assert.That(exception.ParamName).IsEqualTo(parameter);
    }

    private static async Task AssertVertices(IReadOnlyList<int> vertices, int vertexCount) =>
        await Assert.That(vertices).IsEquivalentTo(Enumerable.Range(0, vertexCount), CollectionOrdering.Matching);

    /// <summary>No self-loops, and no two edges between the same two vertices in either direction.</summary>
    private static async Task AssertSimple(IEnumerable<Edge<int>> edges)
    {
        var seen = new HashSet<(int, int)>();
        foreach (var edge in edges)
        {
            await Assert.That(edge.Target).IsNotEqualTo(edge.Source);
            await Assert.That(seen.Add((Math.Min(edge.Source, edge.Target), Math.Max(edge.Source, edge.Target)))).IsTrue();
        }
    }

    /// <summary>No self-loops, and no two edges from the same source to the same target.</summary>
    private static async Task AssertSimpleDirected(IEnumerable<Edge<int>> edges)
    {
        var seen = new HashSet<Edge<int>>();
        foreach (var edge in edges)
        {
            await Assert.That(edge.Target).IsNotEqualTo(edge.Source);
            await Assert.That(seen.Add(edge)).IsTrue();
        }
    }
}
