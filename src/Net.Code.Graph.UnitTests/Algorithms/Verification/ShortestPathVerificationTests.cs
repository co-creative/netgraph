using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Core;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class ShortestPathVerificationTests
{
    private sealed class Road(string source, string target, double length) : IEdge<string>
    {
        public string Source { get; } = source;

        public string Target { get; } = target;

        public double Length { get; set; } = length;

        public override string ToString() => $"{Source}->{Target}";
    }

    private readonly record struct Arc(string Source, string Target, int Weight) : IEdge<string>;

    private static DirectedAdjacencyGraph<string, Arc> Network() => Graph.CreateDirected<string, Arc>(
    [
        new("A", "B", 4), new("A", "C", 1), new("C", "B", 2), new("B", "D", 1), new("C", "D", 5), new("D", "E", 3),
    ]);

    [Fact]
    public void Dijkstra_result_is_proved_optimal()
    {
        var graph = Network();

        var verification = graph.Dijkstra("A", e => e.Weight).Verify(graph, e => e.Weight);

        Assert.True(verification.IsValid);
        Assert.Empty(verification.Violations);
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
    }

    [Fact]
    public void Undirected_dijkstra_with_double_weights_is_proved_optimal()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("A", "B", 0.1), new("B", "C", 0.2), new("A", "C", 0.3), new("C", "D", 0.7)]);

        var verification = graph.Dijkstra("D", e => e.Length).Verify(graph, e => e.Length);

        Assert.True(verification.IsValid, verification.ToString());
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
    }

    [Fact]
    public void Unweighted_shortest_paths_are_verified_with_unit_weights()
    {
        var graph = Network();

        var verification = graph.ShortestPaths("A").Verify(graph, _ => 1);

        Assert.True(verification.IsValid);
    }

    [Fact]
    public void A_weight_lowered_after_the_computation_is_reported_on_its_edge()
    {
        var shortcut = new Road("A", "D", 10);
        var graph = Graph.CreateDirected<string, Road>([new("A", "B", 1), new("B", "C", 1), new("C", "D", 1), shortcut]);
        var result = graph.Dijkstra("A", e => e.Length);

        shortcut.Length = 1;
        var verification = result.Verify(graph, e => e.Length);

        Assert.False(verification.IsValid);
        var violation = Assert.Single(verification.Violations);
        Assert.Equal(CertificateViolationKind.EdgeConstraint, violation.Kind);
        Assert.Equal([shortcut], violation.Edges);
        Assert.Equal(["A", "D"], violation.Vertices);
    }

    [Fact]
    public void A_distance_one_too_low_is_reported_on_the_edges_of_that_vertex()
    {
        var graph = Network();
        var result = Tamper(graph, graph.Dijkstra("A", e => e.Weight), (topology, cost, _, _) => cost[Id(topology, "B")]--);

        var verification = result.Verify(graph, e => e.Weight);

        Assert.False(verification.IsValid);
        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.ParentNotTight && v.Vertices.Contains("B"));
        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.EdgeConstraint && v.Vertices.SequenceEqual(["B", "D"]));
    }

    [Fact]
    public void A_detached_zero_weight_parent_cycle_is_reported()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("s", "a", 1), new("a", "x", 0), new("x", "y", 0), new("y", "x", 0)]);
        var result = Tamper(graph, graph.Dijkstra("s", e => e.Weight), (topology, _, parent, _) =>
            parent[Id(topology, "x")] = Array.IndexOf(topology.Edges, new Arc("y", "x", 0)));

        var verification = result.Verify(graph, e => e.Weight);

        var violation = Assert.Single(verification.Violations);
        Assert.Equal(CertificateViolationKind.DetachedParent, violation.Kind);
        Assert.Equal(["x", "y"], violation.Vertices.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_source_distance_other_than_zero_is_reported()
    {
        var graph = Network();
        var result = Tamper(graph, graph.Dijkstra("A", e => e.Weight), (topology, cost, _, _) => cost[Id(topology, "A")] = 1);

        var verification = result.Verify(graph, e => e.Weight);

        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.SourceDistance);
    }

    [Fact]
    public void A_parent_edge_that_is_not_in_the_graph_is_reported()
    {
        var graph = Network();
        var result = graph.Dijkstra("A", e => e.Weight);
        var other = Graph.CreateDirected<string, Arc>([new("A", "B", 4), new("A", "C", 1), new("C", "B", 2), new("C", "D", 5), new("D", "E", 3)]);

        var verification = result.Verify(other, e => e.Weight);

        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.MissingEdge && v.Edges.SequenceEqual([new Arc("B", "D", 1)]));
    }

    [Fact]
    public void A_point_to_point_search_is_proved_optimal_for_the_settled_vertices()
    {
        var graph = Network();

        var result = graph.AStar("A", "B", e => e.Weight, _ => 0);
        var verification = result.Verify(graph, e => e.Weight);

        Assert.False(result.IsReachable("E"));
        Assert.True(verification.IsValid, verification.ToString());
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
    }

    [Fact]
    public void An_early_stop_needs_non_negative_weights()
    {
        var graph = Network();
        var result = graph.AStar("A", "B", e => e.Weight, _ => 0);

        var verification = result.Verify(graph, e => e.Target == "E" ? -1 : e.Weight);

        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.NegativeWeight && v.Vertices.SequenceEqual(["D", "E"]));
    }

    [Fact]
    public void An_early_stop_that_settled_out_of_distance_order_cannot_be_proved()
    {
        // A consistent heuristic steers A* to g first; the result is correct, but the cheap edge to the dead end a
        // leaves the settled vertices below d(g), and the checker cannot see past it.
        var graph = Graph.CreateDirected<string, Arc>([new("s", "g", 10), new("s", "a", 1)]);
        var result = graph.AStar("s", "g", e => e.Weight, v => v == "a" ? 1000 : 0);

        var verification = result.Verify(graph, e => e.Weight);

        Assert.Equal(10, result.DistanceTo("g"));
        var violation = Assert.Single(verification.Violations);
        Assert.Equal(CertificateViolationKind.Frontier, violation.Kind);
        Assert.Equal(["s", "a"], violation.Vertices);
    }

    [Fact]
    public void Parent_edges_are_available_in_constant_time_for_reached_vertices()
    {
        var graph = Network();
        var result = graph.AStar("A", "B", e => e.Weight, _ => 0);

        Assert.True(result.TryGetParentEdge("B", out var edge));
        Assert.Equal(new Arc("C", "B", 2), edge);
        Assert.False(result.TryGetParentEdge("A", out _));
        Assert.False(result.TryGetParentEdge("E", out _));
        Assert.False(result.TryGetParentEdge("missing", out _));
    }

    [Fact]
    public void Bellman_ford_without_a_negative_cycle_is_proved_optimal()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 4), new("A", "C", 5), new("B", "C", -2), new("C", "D", 3)]);

        var verification = graph.BellmanFord("A", e => e.Weight).Verify(graph, e => e.Weight);

        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
    }

    [Fact]
    public void Bellman_ford_negative_cycle_is_witnessed()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), new("B", "C", 1), new("C", "D", 1), new("D", "B", -3)]);

        var verification = graph.BellmanFord("A", e => e.Weight).Verify(graph, e => e.Weight);

        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Witnessed, verification.Claim);
    }

    [Fact]
    public void A_cycle_that_is_not_negative_under_the_given_weights_is_reported()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), new("B", "C", 1), new("C", "D", 1), new("D", "B", -3)]);
        var result = graph.BellmanFord("A", e => e.Weight);

        var verification = result.Verify(graph, e => Math.Abs(e.Weight));

        var violation = Assert.Single(verification.Violations);
        Assert.Equal(CertificateViolationKind.CycleProperty, violation.Kind);
        Assert.Equal(3, violation.Edges.Count);
    }

    [Fact]
    public void A_bellman_ford_result_must_reach_every_vertex_its_reached_vertices_lead_to()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1)]);
        var result = graph.BellmanFord("A", e => e.Weight);
        graph.AddEdge(new Arc("B", "C", 1));

        var verification = result.Verify(graph, e => e.Weight);

        var violation = Assert.Single(verification.Violations);
        Assert.Equal(CertificateViolationKind.Frontier, violation.Kind);
    }

    [Fact]
    public void All_pairs_results_are_proved_optimal()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 4), new("A", "C", 5), new("B", "C", -2), new("C", "D", 3), new("D", "A", 1)]);

        Assert.Equal(CertificateClaim.Optimal, AssertValid(graph.FloydWarshall(e => e.Weight).Verify(graph, e => e.Weight)));
        Assert.Equal(CertificateClaim.Optimal, AssertValid(graph.Johnson(e => e.Weight).Verify(graph, e => e.Weight)));
    }

    [Fact]
    public void All_pairs_negative_cycle_is_witnessed()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), new("B", "A", -2)]);

        Assert.Equal(CertificateClaim.Witnessed, AssertValid(graph.FloydWarshall(e => e.Weight).Verify(graph, e => e.Weight)));
    }

    [Fact]
    public void An_all_pairs_distance_beaten_by_a_changed_weight_is_reported()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 4), new("A", "C", 1), new("C", "B", 2)]);
        var result = graph.FloydWarshall(e => e.Weight);

        var verification = result.Verify(graph, e => e.Source == "A" && e.Target == "B" ? 1 : e.Weight);

        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.EdgeConstraint && v.Edges.SequenceEqual([new Arc("A", "B", 4)]));
    }

    [Fact]
    public void Arguments_are_validated()
    {
        var graph = Network();
        var result = graph.Dijkstra("A", e => e.Weight);
        var smaller = Graph.CreateDirected<string, Arc>([new("A", "B", 4)]);

        Assert.Throws<ArgumentNullException>(() => result.Verify((IReadOnlyDirectedGraph<string, Arc>)null!, e => e.Weight));
        Assert.Throws<ArgumentNullException>(() => result.Verify(graph, null!));
        Assert.Throws<ArgumentException>(() => result.Verify(smaller, e => e.Weight));
        Assert.Throws<ArgumentOutOfRangeException>(() => result.Verify(graph, e => e.Weight, -1));
    }

    [Fact]
    public void Integer_overflow_in_a_check_is_a_violation()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", int.MaxValue), new("B", "C", 0)]);
        var result = graph.Dijkstra("A", e => e.Weight);

        var verification = result.Verify(graph, e => e.Target == "C" ? 1 : e.Weight);

        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.Overflow);
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 100; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Random_results_verify_and_tampered_ones_do_not(int seed)
    {
        var graph = GraphShape.Create(seed).ToDirected(VertexKinds.String);
        var source = graph.Vertices.First();
        var result = graph.Dijkstra(source, e => e.Weight);

        Assert.True(result.Verify(graph, e => e.Weight).IsValid);

        // Lower the distance of one reached vertex other than the source by one: its parent edge is no longer tight.
        var victim = result.Distances.Keys.Skip(1).FirstOrDefault();
        if (victim is not null)
        {
            var tampered = Tamper(graph, result, (topology, cost, _, _) => cost[Id(topology, victim)]--);
            var verification = tampered.Verify(graph, e => e.Weight);
            Assert.False(verification.IsValid);
            Assert.Contains(verification.Violations, v => v.Vertices.Contains(victim));
        }
    }

    private static CertificateClaim AssertValid<TVertex, TEdge>(VerificationResult<TVertex, TEdge> verification)
    {
        Assert.True(verification.IsValid, verification.ToString());
        return verification.Claim;
    }

    private static int Id<TEdge>(Topology<string, TEdge> topology, string vertex)
        where TEdge : IEdge<string> =>
        topology.TryGetId(vertex, out var id) ? id : throw new KeyNotFoundException(vertex);

    /// <summary>Rebuilds a result from its public data, lets the test change it, and wraps it again.</summary>
    private static ShortestPathResult<string, TEdge, int> Tamper<TEdge>(
        DirectedAdjacencyGraph<string, TEdge> graph,
        ShortestPathResult<string, TEdge, int> result,
        Action<Topology<string, TEdge>, int[], int[], bool[]> change)
        where TEdge : IEdge<string>
    {
        var topology = Topology<string, TEdge>.Of(graph);
        var n = topology.VertexCount;
        var cost = new int[n];
        var parent = new int[n];
        var final = new bool[n];
        for (var id = 0; id < n; id++)
        {
            var vertex = topology.Vertices[id];
            final[id] = result.TryGetDistance(vertex, out cost[id]);
            parent[id] = result.TryGetParentEdge(vertex, out var edge) ? Array.IndexOf(topology.Edges, edge) : -1;
        }

        change(topology, cost, parent, final);
        return new ShortestPathResult<string, TEdge, int>(topology, Id(topology, result.Source), cost, parent, final);
    }
}
