using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class MaxFlowVerificationTests
{
    private readonly record struct Pipe(string Source, string Target, double Capacity) : IEdge<string>;

    private static DirectedAdjacencyGraph<string, Pipe> Network() => Graph.CreateDirected<string, Pipe>(
    [
        new("s", "a", 3), new("s", "b", 2), new("a", "b", 1), new("a", "t", 2), new("b", "t", 3),
    ]);

    [Fact]
    public void Edmonds_karp_flow_is_proved_maximum()
    {
        var graph = Network();

        var verification = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity).Verify(graph, e => e.Capacity);

        Assert.True(verification.IsValid, verification.ToString());
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
    }

    [Fact]
    public void The_result_names_its_source_and_sink()
    {
        var result = Network().EdmondsKarpMaxFlow("s", "t", e => e.Capacity);

        Assert.Equal("s", result.Source);
        Assert.Equal("t", result.Sink);
    }

    [Fact]
    public void Floating_point_rounding_within_the_tolerance_is_accepted()
    {
        var pipe = new Pipe("s", "t", 3.0);
        var graph = Graph.CreateDirected<string, Pipe>([pipe]);
        var result = new MaxFlowResult<string, Pipe>("s", "t", 2.9999999999, [new(pipe, 2.9999999999)], [pipe], ["s"], ["t"]);

        Assert.True(result.Verify(graph, e => e.Capacity).IsValid);
        Assert.False(result.Verify(graph, e => e.Capacity, tolerance: 0).IsValid);
    }

    [Fact]
    public void A_capacity_raised_on_a_cut_edge_after_the_computation_is_reported()
    {
        var graph = Network();
        var result = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity);

        var verification = result.Verify(graph, e => e.Source == "s" && e.Target == "b" ? 5 : e.Capacity);

        Assert.False(verification.IsValid);
        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.CutNotSaturated && v.Edges.SequenceEqual([new Pipe("s", "b", 2)]));
        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.Value);
    }

    [Fact]
    public void A_capacity_lowered_below_the_flow_is_reported()
    {
        var graph = Network();
        var result = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity);

        var verification = result.Verify(graph, e => e.Source == "b" && e.Target == "t" ? 1 : e.Capacity);

        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.Capacity && v.Vertices.SequenceEqual(["b", "t"]));
    }

    [Fact]
    public void A_flow_that_is_not_conserved_is_reported()
    {
        var graph = Graph.CreateDirected<string, Pipe>([new("s", "a", 2), new("a", "t", 2)]);
        var tampered = new MaxFlowResult<string, Pipe>(
            "s", "t", 2, [new(new("s", "a", 2), 2), new(new("a", "t", 2), 1)], [new("s", "a", 2)], ["s"], ["a", "t"]);

        var verification = tampered.Verify(graph, e => e.Capacity);

        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.Conservation && v.Vertices.SequenceEqual(["a"]));
    }

    [Fact]
    public void A_wrong_flow_value_is_reported()
    {
        var graph = Graph.CreateDirected<string, Pipe>([new("s", "t", 2)]);
        var tampered = new MaxFlowResult<string, Pipe>("s", "t", 3, [new(new("s", "t", 2), 2)], [new("s", "t", 2)], ["s"], ["t"]);

        var violations = tampered.Verify(graph, e => e.Capacity).Violations;

        Assert.Equal(2, violations.Count);
        Assert.All(violations, v => Assert.Equal(CertificateViolationKind.Value, v.Kind));
    }

    [Fact]
    public void A_partition_with_the_source_on_the_sink_side_is_reported()
    {
        var graph = Graph.CreateDirected<string, Pipe>([new("s", "t", 2)]);
        var tampered = new MaxFlowResult<string, Pipe>("s", "t", 2, [new(new("s", "t", 2), 2)], [], [], ["s", "t"]);

        var violation = Assert.Single(tampered.Verify(graph, e => e.Capacity).Violations);

        Assert.Equal(CertificateViolationKind.Partition, violation.Kind);
    }

    [Fact]
    public void Flows_that_do_not_match_the_graph_edges_are_reported()
    {
        var graph = Network();
        var result = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity);
        graph.AddEdge(new Pipe("s", "t", 1));

        var violation = Assert.Single(result.Verify(graph, e => e.Capacity).Violations);

        Assert.Equal(CertificateViolationKind.MissingEdge, violation.Kind);
    }

    [Fact]
    public void Arguments_are_validated()
    {
        var graph = Network();
        var result = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity);
        var other = Graph.CreateDirected<string, Pipe>([new("x", "y", 1)]);

        Assert.Throws<ArgumentNullException>(() => result.Verify(null!, e => e.Capacity));
        Assert.Throws<ArgumentNullException>(() => result.Verify(graph, null!));
        Assert.Throws<ArgumentException>(() => result.Verify(other, e => e.Capacity));
        Assert.Throws<ArgumentOutOfRangeException>(() => result.Verify(graph, e => e.Capacity, double.NaN));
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
    public void Random_flows_verify_and_tampered_ones_do_not(int seed)
    {
        var graph = GraphShape.Create(seed).ToDirected(VertexKinds.Int);
        if (graph.VertexCount < 2)
        {
            return;
        }

        var random = new Random(seed);
        var vertices = graph.Vertices.ToArray();
        var source = vertices[random.Next(vertices.Length)];
        var sink = vertices.Where(v => v != source).ElementAt(random.Next(vertices.Length - 1));
        double Capacity(WEdge<int> edge) => edge.Weight + 0.25;

        var result = graph.EdmondsKarpMaxFlow(source, sink, Capacity);
        Assert.True(result.Verify(graph, Capacity).IsValid);

        var tampered = new MaxFlowResult<int, WEdge<int>>(
            source, sink, result.MaxFlow + 1, result.EdgeFlows, result.MinCutEdges, result.SourcePartition, result.SinkPartition);
        Assert.False(tampered.Verify(graph, Capacity).IsValid);
    }
}
