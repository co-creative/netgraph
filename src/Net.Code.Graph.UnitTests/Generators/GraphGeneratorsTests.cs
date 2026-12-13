namespace Net.Code.Graph.UnitTests.Generators;

public sealed class GraphGeneratorsTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(5, 4)]
    public void Path_has_n_minus_one_edges_in_a_line(int vertexCount, int edgeCount)
    {
        var graph = GraphGenerators.Path(vertexCount);

        AssertVertices(graph.Vertices, vertexCount);
        Assert.Equal(edgeCount, graph.EdgeCount);
        Assert.All(graph.Edges, edge => Assert.Equal(edge.Source + 1, edge.Target));
    }

    [Fact]
    public void Directed_path_points_from_each_vertex_to_the_next()
    {
        var graph = GraphGenerators.DirectedPath(4);

        AssertVertices(graph.Vertices, 4);
        Assert.Equal([new(0, 1), new(1, 2), new(2, 3)], graph.Edges);
    }

    [Fact]
    public void Cycle_gives_every_vertex_degree_two()
    {
        var graph = GraphGenerators.Cycle(6);

        AssertVertices(graph.Vertices, 6);
        Assert.Equal(6, graph.EdgeCount);
        Assert.All(graph.Degrees().Values, degree => Assert.Equal(2, degree));
        Assert.Equal(1, graph.ConnectedComponents().ComponentCount);
    }

    [Fact]
    public void Directed_cycle_gives_every_vertex_one_edge_in_and_one_out()
    {
        var graph = GraphGenerators.DirectedCycle(5);

        Assert.Equal(5, graph.EdgeCount);
        Assert.All(graph.InDegrees().Values, degree => Assert.Equal(1, degree));
        Assert.All(graph.OutDegrees().Values, degree => Assert.Equal(1, degree));
        Assert.Equal(1, graph.StronglyConnectedComponents().ComponentCount);
    }

    [Fact]
    public void Directed_cycle_of_two_vertices_is_one_edge_each_way()
    {
        var graph = GraphGenerators.DirectedCycle(2);

        Assert.Equal([new(0, 1), new(1, 0)], graph.Edges);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    public void Complete_joins_every_pair_once(int vertexCount)
    {
        var graph = GraphGenerators.Complete(vertexCount);

        AssertVertices(graph.Vertices, vertexCount);
        Assert.Equal(vertexCount * (vertexCount - 1) / 2, graph.EdgeCount);
        AssertSimple(graph.Edges);
        Assert.All(graph.Degrees().Values, degree => Assert.Equal(vertexCount - 1, degree));
    }

    [Fact]
    public void Star_joins_the_center_to_every_other_vertex()
    {
        var graph = GraphGenerators.Star(5);

        AssertVertices(graph.Vertices, 5);
        Assert.Equal(4, graph.EdgeCount);
        Assert.Equal(4, graph.Degree(0));
        Assert.All(Enumerable.Range(1, 4), leaf => Assert.Equal(1, graph.Degree(leaf)));
    }

    [Fact]
    public void Grid_numbers_vertices_row_by_row_and_joins_neighbors()
    {
        var graph = GraphGenerators.Grid(3, 4);

        AssertVertices(graph.Vertices, 12);
        Assert.Equal((3 * 3) + (4 * 2), graph.EdgeCount);
        var degrees = graph.Degrees();
        Assert.All(new[] { 0, 3, 8, 11 }, corner => Assert.Equal(2, degrees[corner]));
        Assert.Equal(3, degrees[1]);
        Assert.Equal(4, degrees[5]);
        Assert.Contains(new Edge<int>(5, 6), graph.Edges);
        Assert.Contains(new Edge<int>(5, 9), graph.Edges);
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(1, 1)]
    [InlineData(1, 5)]
    public void Thin_grids_are_empty_or_paths(int rows, int columns)
    {
        var graph = GraphGenerators.Grid(rows, columns);

        AssertVertices(graph.Vertices, rows * columns);
        Assert.Equal(Math.Max((rows * columns) - 1, 0), graph.EdgeCount);
    }

    [Fact]
    public void Complete_bipartite_joins_each_side_only_to_the_other()
    {
        var graph = GraphGenerators.CompleteBipartite(2, 3);

        AssertVertices(graph.Vertices, 5);
        Assert.Equal(6, graph.EdgeCount);
        Assert.All(graph.Edges, edge =>
        {
            Assert.InRange(edge.Source, 0, 1);
            Assert.InRange(edge.Target, 2, 4);
        });
    }

    [Theory]
    [InlineData(2, 0, 1)]
    [InlineData(2, 3, 15)]
    [InlineData(3, 2, 13)]
    [InlineData(1, 4, 5)]
    public void Balanced_tree_has_the_expected_size_and_is_a_tree(int branchingFactor, int height, int vertexCount)
    {
        var graph = GraphGenerators.BalancedTree(branchingFactor, height);

        AssertVertices(graph.Vertices, vertexCount);
        Assert.Equal(vertexCount - 1, graph.EdgeCount);
        Assert.Equal(1, graph.ConnectedComponents().ComponentCount);
        Assert.All(graph.Edges, edge => Assert.Equal((edge.Target - 1) / branchingFactor, edge.Source));
    }

    [Fact]
    public void Erdos_renyi_with_probability_zero_has_every_vertex_and_no_edges()
    {
        var graph = GraphGenerators.ErdosRenyi(10, 0, seed: 1);

        AssertVertices(graph.Vertices, 10);
        Assert.Equal(0, graph.EdgeCount);
    }

    [Fact]
    public void Erdos_renyi_with_probability_one_is_complete()
    {
        var graph = GraphGenerators.ErdosRenyi(9, 1, seed: 1);

        Assert.Equal(36, graph.EdgeCount);
        Assert.Equal(GraphGenerators.Complete(9).Edges.ToHashSet(), graph.Edges.ToHashSet());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Erdos_renyi_without_pairs_has_no_edges(int vertexCount)
    {
        var graph = GraphGenerators.ErdosRenyi(vertexCount, 0.5, seed: 3);

        AssertVertices(graph.Vertices, vertexCount);
        Assert.Equal(0, graph.EdgeCount);
    }

    [Fact]
    public void Erdos_renyi_edge_count_is_close_to_its_expectation()
    {
        const int vertexCount = 2000;
        const double probability = 0.01;
        var expected = probability * vertexCount * (vertexCount - 1) / 2;
        var deviation = Math.Sqrt(expected * (1 - probability));

        var graph = GraphGenerators.ErdosRenyi(vertexCount, probability, seed: 42);

        AssertVertices(graph.Vertices, vertexCount);
        AssertSimple(graph.Edges);
        Assert.All(graph.Edges, edge => Assert.True(edge.Source < edge.Target));
        Assert.InRange(graph.EdgeCount, expected - (6 * deviation), expected + (6 * deviation));
    }

    [Fact]
    public void Erdos_renyi_with_a_tiny_probability_has_no_edges_on_a_small_graph()
    {
        var graph = GraphGenerators.ErdosRenyi(100, 1e-300, seed: 5);

        Assert.Equal(0, graph.EdgeCount);
    }

    [Fact]
    public void The_same_seed_gives_the_same_graph()
    {
        Assert.Equal(GraphGenerators.ErdosRenyi(200, 0.05, 7).Edges, GraphGenerators.ErdosRenyi(200, 0.05, 7).Edges);
        Assert.Equal(GraphGenerators.RandomDirected(200, 0.05, 7).Edges, GraphGenerators.RandomDirected(200, 0.05, 7).Edges);
        Assert.Equal(GraphGenerators.RandomDag(200, 0.05, 7).Edges, GraphGenerators.RandomDag(200, 0.05, 7).Edges);
        Assert.Equal(GraphGenerators.BarabasiAlbert(200, 3, 7).Edges, GraphGenerators.BarabasiAlbert(200, 3, 7).Edges);
        Assert.Equal(GraphGenerators.WattsStrogatz(200, 4, 0.3, 7).Edges, GraphGenerators.WattsStrogatz(200, 4, 0.3, 7).Edges);
    }

    [Fact]
    public void A_seed_gives_the_same_graph_on_every_machine()
    {
        // Pinned output: a change here means that seeded graphs changed for every user.
        Assert.Equal("(0, 1) (0, 2) (0, 3) (0, 4) (3, 4) (1, 5) (2, 5)", string.Join(" ", GraphGenerators.ErdosRenyi(6, 0.4, seed: 1).Edges));
        Assert.Equal("(0, 1) (0, 2) (1, 0) (2, 0) (3, 0) (3, 2)", string.Join(" ", GraphGenerators.RandomDirected(4, 0.4, seed: 1).Edges));
        Assert.Equal("(0, 1) (0, 2) (3, 0) (3, 1) (4, 1) (4, 3) (5, 3) (5, 0)", string.Join(" ", GraphGenerators.BarabasiAlbert(6, 2, seed: 1).Edges));
        Assert.Equal("(0, 2) (1, 2) (2, 3) (3, 5) (4, 3) (5, 1)", string.Join(" ", GraphGenerators.WattsStrogatz(6, 2, 0.5, seed: 1).Edges));
    }

    [Fact]
    public void Different_seeds_give_different_graphs()
    {
        Assert.NotEqual(GraphGenerators.ErdosRenyi(200, 0.05, 1).Edges, GraphGenerators.ErdosRenyi(200, 0.05, 2).Edges);
        Assert.NotEqual(GraphGenerators.RandomDirected(200, 0.05, 1).Edges, GraphGenerators.RandomDirected(200, 0.05, 2).Edges);
        Assert.NotEqual(GraphGenerators.BarabasiAlbert(200, 3, 1).Edges, GraphGenerators.BarabasiAlbert(200, 3, 2).Edges);
        Assert.NotEqual(GraphGenerators.WattsStrogatz(200, 4, 0.3, 1).Edges, GraphGenerators.WattsStrogatz(200, 4, 0.3, 2).Edges);
    }

    [Fact]
    public void Random_directed_with_probability_one_has_every_ordered_pair()
    {
        var graph = GraphGenerators.RandomDirected(5, 1, seed: 0);

        Assert.Equal(20, graph.EdgeCount);
        AssertSimpleDirected(graph.Edges);
    }

    [Fact]
    public void Random_directed_edge_count_is_close_to_its_expectation()
    {
        const int vertexCount = 1000;
        const double probability = 0.02;
        var expected = probability * vertexCount * (vertexCount - 1);
        var deviation = Math.Sqrt(expected * (1 - probability));

        var graph = GraphGenerators.RandomDirected(vertexCount, probability, seed: 11);

        AssertVertices(graph.Vertices, vertexCount);
        AssertSimpleDirected(graph.Edges);
        Assert.InRange(graph.EdgeCount, expected - (6 * deviation), expected + (6 * deviation));
    }

    [Fact]
    public void Random_dag_is_acyclic_and_points_forward()
    {
        var graph = GraphGenerators.RandomDag(300, 0.1, seed: 13);

        AssertVertices(graph.Vertices, 300);
        Assert.True(graph.EdgeCount > 0);
        Assert.All(graph.Edges, edge => Assert.True(edge.Source < edge.Target));
        Assert.False(graph.TopologicalSort().HasCycle);
    }

    [Fact]
    public void Random_dag_with_probability_one_has_every_forward_edge()
    {
        var graph = GraphGenerators.RandomDag(6, 1, seed: 0);

        Assert.Equal(15, graph.EdgeCount);
        Assert.False(graph.TopologicalSort().HasCycle);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(10, 1)]
    [InlineData(10, 3)]
    [InlineData(500, 5)]
    public void Barabasi_albert_has_m_times_n_minus_m_edges_and_is_connected(int vertexCount, int edgesPerVertex)
    {
        var graph = GraphGenerators.BarabasiAlbert(vertexCount, edgesPerVertex, seed: 17);

        AssertVertices(graph.Vertices, vertexCount);
        Assert.Equal(edgesPerVertex * (vertexCount - edgesPerVertex), graph.EdgeCount);
        AssertSimple(graph.Edges);
        Assert.Equal(1, graph.ConnectedComponents().ComponentCount);
        var degrees = graph.Degrees();
        Assert.All(Enumerable.Range(edgesPerVertex + 1, vertexCount - edgesPerVertex - 1), vertex => Assert.True(degrees[vertex] >= edgesPerVertex));
    }

    [Fact]
    public void Barabasi_albert_grows_hubs()
    {
        var graph = GraphGenerators.BarabasiAlbert(2000, 2, seed: 19);

        Assert.True(graph.Degrees().Values.Max() > 40);
    }

    [Fact]
    public void Watts_strogatz_without_rewiring_is_a_ring_lattice()
    {
        var graph = GraphGenerators.WattsStrogatz(10, 4, 0, seed: 23);

        AssertVertices(graph.Vertices, 10);
        Assert.Equal(20, graph.EdgeCount);
        Assert.All(graph.Degrees().Values, degree => Assert.Equal(4, degree));
        Assert.All(graph.Edges, edge => Assert.Contains((edge.Target - edge.Source + 10) % 10, new[] { 1, 2 }));
    }

    [Theory]
    [InlineData(0.2)]
    [InlineData(1)]
    public void Watts_strogatz_keeps_its_edge_count_and_stays_simple(double rewiringProbability)
    {
        var graph = GraphGenerators.WattsStrogatz(300, 6, rewiringProbability, seed: 29);

        Assert.Equal(900, graph.EdgeCount);
        AssertSimple(graph.Edges);
        Assert.Equal(6 * 300, graph.Degrees().Values.Sum());
    }

    [Fact]
    public void Watts_strogatz_with_rewiring_changes_some_edges()
    {
        var ring = GraphGenerators.WattsStrogatz(100, 4, 0, seed: 31).Edges.ToHashSet();
        var rewired = GraphGenerators.WattsStrogatz(100, 4, 0.5, seed: 31).Edges;

        Assert.Contains(rewired, edge => !ring.Contains(edge));
    }

    [Fact]
    public void Watts_strogatz_on_a_dense_ring_terminates()
    {
        var graph = GraphGenerators.WattsStrogatz(5, 4, 1, seed: 37);

        Assert.Equal(10, graph.EdgeCount);
        AssertSimple(graph.Edges);
    }

    [Fact]
    public void Watts_strogatz_with_no_neighbors_has_no_edges()
    {
        Assert.Equal(0, GraphGenerators.WattsStrogatz(0, 0, 0.5, seed: 1).VertexCount);
        Assert.Equal(0, GraphGenerators.WattsStrogatz(4, 0, 0.5, seed: 1).EdgeCount);
    }

    [Fact]
    public void Without_a_seed_the_random_generators_still_build_valid_graphs()
    {
        Assert.Equal(30, GraphGenerators.ErdosRenyi(30, 0.2).VertexCount);
        Assert.Equal(27 * 3, GraphGenerators.BarabasiAlbert(30, 3).EdgeCount);
        Assert.Equal(60, GraphGenerators.WattsStrogatz(30, 4, 0.2).EdgeCount);
        Assert.False(GraphGenerators.RandomDag(30, 0.3).TopologicalSort().HasCycle);
    }

    public static TheoryData<string, Action> InvalidArguments() => new()
    {
        { "vertexCount", () => GraphGenerators.Path(-1) },
        { "vertexCount", () => GraphGenerators.DirectedPath(-1) },
        { "vertexCount", () => GraphGenerators.Cycle(2) },
        { "vertexCount", () => GraphGenerators.DirectedCycle(1) },
        { "vertexCount", () => GraphGenerators.Complete(-1) },
        { "vertexCount", () => GraphGenerators.Complete(70_000) },
        { "vertexCount", () => GraphGenerators.Star(-1) },
        { "rows", () => GraphGenerators.Grid(-1, 3) },
        { "columns", () => GraphGenerators.Grid(3, -1) },
        { "rows", () => GraphGenerators.Grid(100_000, 100_000) },
        { "leftCount", () => GraphGenerators.CompleteBipartite(-1, 3) },
        { "rightCount", () => GraphGenerators.CompleteBipartite(3, -1) },
        { "branchingFactor", () => GraphGenerators.BalancedTree(0, 3) },
        { "height", () => GraphGenerators.BalancedTree(2, -1) },
        { "height", () => GraphGenerators.BalancedTree(2, 40) },
        { "vertexCount", () => GraphGenerators.ErdosRenyi(-1, 0.5) },
        { "edgeProbability", () => GraphGenerators.ErdosRenyi(10, -0.1) },
        { "edgeProbability", () => GraphGenerators.ErdosRenyi(10, 1.1) },
        { "edgeProbability", () => GraphGenerators.ErdosRenyi(10, double.NaN) },
        { "edgeProbability", () => GraphGenerators.RandomDirected(10, double.NaN) },
        { "edgeProbability", () => GraphGenerators.RandomDag(10, 2) },
        { "vertexCount", () => GraphGenerators.RandomDag(-1, 0.5) },
        { "vertexCount", () => GraphGenerators.ErdosRenyi(100_000, 0.5) },
        { "vertexCount", () => GraphGenerators.RandomDirected(100_000, 0.5) },
        { "edgesPerVertex", () => GraphGenerators.BarabasiAlbert(10, 0) },
        { "vertexCount", () => GraphGenerators.BarabasiAlbert(3, 3) },
        { "vertexCount", () => GraphGenerators.WattsStrogatz(-1, 0, 0.5) },
        { "nearestNeighbors", () => GraphGenerators.WattsStrogatz(10, -2, 0.5) },
        { "nearestNeighbors", () => GraphGenerators.WattsStrogatz(10, 3, 0.5) },
        { "nearestNeighbors", () => GraphGenerators.WattsStrogatz(10, 10, 0.5) },
        { "rewiringProbability", () => GraphGenerators.WattsStrogatz(10, 4, double.NaN) },
        { "rewiringProbability", () => GraphGenerators.WattsStrogatz(10, 4, 1.5) },
    };

    [Theory]
    [MemberData(nameof(InvalidArguments))]
    public void Invalid_arguments_throw_argument_out_of_range(string parameter, Action generate)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(generate);
        Assert.Equal(parameter, exception.ParamName);
    }

    private static void AssertVertices(IReadOnlyList<int> vertices, int vertexCount) =>
        Assert.Equal(Enumerable.Range(0, vertexCount), vertices);

    /// <summary>No self-loops, and no two edges between the same two vertices in either direction.</summary>
    private static void AssertSimple(IEnumerable<Edge<int>> edges)
    {
        var seen = new HashSet<(int, int)>();
        foreach (var edge in edges)
        {
            Assert.NotEqual(edge.Source, edge.Target);
            Assert.True(seen.Add((Math.Min(edge.Source, edge.Target), Math.Max(edge.Source, edge.Target))));
        }
    }

    /// <summary>No self-loops, and no two edges from the same source to the same target.</summary>
    private static void AssertSimpleDirected(IEnumerable<Edge<int>> edges)
    {
        var seen = new HashSet<Edge<int>>();
        foreach (var edge in edges)
        {
            Assert.NotEqual(edge.Source, edge.Target);
            Assert.True(seen.Add(edge));
        }
    }
}
