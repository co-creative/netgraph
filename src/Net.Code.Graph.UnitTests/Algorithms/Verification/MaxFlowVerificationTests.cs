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

    [Test]
    public async Task Edmonds_karp_flow_is_proved_maximum()
    {
        var graph = Network();

        var verification = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity).Verify(graph, e => e.Capacity);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public async Task The_result_names_its_source_and_sink()
    {
        var result = Network().EdmondsKarpMaxFlow("s", "t", e => e.Capacity);

        await Assert.That(result.Source).IsEqualTo("s");
        await Assert.That(result.Sink).IsEqualTo("t");
    }

    [Test]
    public async Task Floating_point_rounding_within_the_tolerance_is_accepted()
    {
        var pipe = new Pipe("s", "t", 3.0);
        var graph = Graph.CreateDirected<string, Pipe>([pipe]);
        var result = new MaxFlowResult<string, Pipe>("s", "t", 2.9999999999, [new(pipe, 2.9999999999)], [pipe], ["s"], ["t"]);

        await Assert.That(result.Verify(graph, e => e.Capacity).IsValid).IsTrue();
        await Assert.That(result.Verify(graph, e => e.Capacity, tolerance: 0).IsValid).IsFalse();
    }

    [Test]
    public async Task A_capacity_raised_on_a_cut_edge_after_the_computation_is_reported()
    {
        var graph = Network();
        var result = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity);

        var verification = result.Verify(graph, e => e.Source == "s" && e.Target == "b" ? 5 : e.Capacity);

        await Assert.That(verification.IsValid).IsFalse();
        await Assert.That(verification.Violations).Contains(v => v.Kind == CertificateViolationKind.CutNotSaturated && v.Edges.SequenceEqual([new Pipe("s", "b", 2)]));
        await Assert.That(verification.Violations).Contains(v => v.Kind == CertificateViolationKind.Value);
    }

    [Test]
    public async Task A_capacity_lowered_below_the_flow_is_reported()
    {
        var graph = Network();
        var result = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity);

        var verification = result.Verify(graph, e => e.Source == "b" && e.Target == "t" ? 1 : e.Capacity);

        await Assert.That(verification.Violations).Contains(v => v.Kind == CertificateViolationKind.Capacity && v.Vertices.SequenceEqual(["b", "t"]));
    }

    [Test]
    public async Task A_flow_that_is_not_conserved_is_reported()
    {
        var graph = Graph.CreateDirected<string, Pipe>([new("s", "a", 2), new("a", "t", 2)]);
        var tampered = new MaxFlowResult<string, Pipe>(
            "s", "t", 2, [new(new("s", "a", 2), 2), new(new("a", "t", 2), 1)], [new("s", "a", 2)], ["s"], ["a", "t"]);

        var verification = tampered.Verify(graph, e => e.Capacity);

        await Assert.That(verification.Violations).Contains(v => v.Kind == CertificateViolationKind.Conservation && v.Vertices.SequenceEqual(["a"]));
    }

    [Test]
    public async Task A_wrong_flow_value_is_reported()
    {
        var graph = Graph.CreateDirected<string, Pipe>([new("s", "t", 2)]);
        var tampered = new MaxFlowResult<string, Pipe>("s", "t", 3, [new(new("s", "t", 2), 2)], [new("s", "t", 2)], ["s"], ["t"]);

        var violations = tampered.Verify(graph, e => e.Capacity).Violations;

        await Assert.That(violations.Count).IsEqualTo(2);
        foreach (var v in violations)
        {
            await Assert.That(v.Kind).IsEqualTo(CertificateViolationKind.Value);
        }
    }

    [Test]
    public async Task A_partition_with_the_source_on_the_sink_side_is_reported()
    {
        var graph = Graph.CreateDirected<string, Pipe>([new("s", "t", 2)]);
        var tampered = new MaxFlowResult<string, Pipe>("s", "t", 2, [new(new("s", "t", 2), 2)], [], [], ["s", "t"]);

        var violation = await Assert.That(tampered.Verify(graph, e => e.Capacity).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.Partition);
    }

    [Test]
    public async Task Flows_that_do_not_match_the_graph_edges_are_reported()
    {
        var graph = Network();
        var result = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity);
        graph.AddEdge(new Pipe("s", "t", 1));

        var violation = await Assert.That(result.Verify(graph, e => e.Capacity).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.MissingEdge);
    }

    [Test]
    public void Arguments_are_validated()
    {
        var graph = Network();
        var result = graph.EdmondsKarpMaxFlow("s", "t", e => e.Capacity);
        var other = Graph.CreateDirected<string, Pipe>([new("x", "y", 1)]);

        Assert.ThrowsExactly<ArgumentNullException>(() => result.Verify(null!, e => e.Capacity));
        Assert.ThrowsExactly<ArgumentNullException>(() => result.Verify(graph, null!));
        Assert.ThrowsExactly<ArgumentException>(() => result.Verify(other, e => e.Capacity));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => result.Verify(graph, e => e.Capacity, double.NaN));
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 100; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Random_flows_verify_and_tampered_ones_do_not(int seed)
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
        await Assert.That(result.Verify(graph, Capacity).IsValid).IsTrue();

        var tampered = new MaxFlowResult<int, WEdge<int>>(
            source, sink, result.MaxFlow + 1, result.EdgeFlows, result.MinCutEdges, result.SourcePartition, result.SinkPartition);
        await Assert.That(tampered.Verify(graph, Capacity).IsValid).IsFalse();
    }
}
