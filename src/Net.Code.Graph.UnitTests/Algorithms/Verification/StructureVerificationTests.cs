using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class StructureVerificationTests
{
    [Fact]
    public void A_topological_order_is_proved()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c"), ("d", "c")]);

        var verification = graph.TopologicalSort().Verify(graph);

        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
    }

    [Fact]
    public void A_cyclic_dependency_is_witnessed()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var verification = graph.TopologicalSort().Verify(graph);

        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Witnessed, verification.Claim);
    }

    [Fact]
    public void An_edge_added_against_the_order_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);
        var result = graph.TopologicalSort();
        graph.AddEdge(new Edge<string>("c", "a"));

        var verification = result.Verify(graph);

        var violation = Assert.Single(verification.Violations);
        Assert.Equal(CertificateViolationKind.BackwardEdge, violation.Kind);
        Assert.Equal([new Edge<string>("c", "a")], violation.Edges);
    }

    [Fact]
    public void A_vertex_missing_from_the_order_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);
        var result = graph.TopologicalSort();
        graph.AddVertex("z");

        var violation = Assert.Single(result.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.Partition, violation.Kind);
        Assert.Equal(["z"], violation.Vertices);
    }

    [Fact]
    public void A_tampered_cycle_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);
        var tampered = new TopologicalSortResult<string>([], ["a", "b", "c"], ["a", "c", "b"]);

        var verification = tampered.Verify(graph);

        Assert.False(verification.IsValid);
        Assert.All(verification.Violations, v => Assert.Equal(CertificateViolationKind.NotACycle, v.Kind));
        Assert.Equal(3, verification.Violations.Count);
    }

    [Fact]
    public void A_cyclic_result_without_a_cycle_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "a")]);
        var tampered = new TopologicalSortResult<string>([], ["a", "b"], []);

        var violation = Assert.Single(tampered.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.NotACycle, violation.Kind);
    }

    [Fact]
    public void Weak_strong_and_undirected_components_are_proved()
    {
        var directed = Graph.CreateDirected<string>([("a", "b"), ("b", "a"), ("b", "c"), ("d", "e")]);
        var undirected = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        undirected.AddVertex("e");

        Assert.True(directed.WeaklyConnectedComponents().Verify(directed, ComponentKind.Weak).IsValid);
        Assert.True(directed.StronglyConnectedComponents().Verify(directed, ComponentKind.Strong).IsValid);
        var verification = undirected.ConnectedComponents().Verify(undirected);
        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
    }

    [Fact]
    public void Strong_components_checked_as_weak_ones_are_not_maximal()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "a"), ("b", "c")]);

        var violation = Assert.Single(graph.StronglyConnectedComponents().Verify(graph, ComponentKind.Weak).Violations);

        Assert.Equal(CertificateViolationKind.NotMaximal, violation.Kind);
        Assert.Equal([new Edge<string>("b", "c")], violation.Edges);
    }

    [Fact]
    public void Weak_components_checked_as_strong_ones_are_not_strongly_connected()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);

        var violations = graph.WeaklyConnectedComponents().Verify(graph, ComponentKind.Strong).Violations;

        Assert.Contains(violations, v => v.Kind == CertificateViolationKind.NotConnected);
    }

    [Fact]
    public void A_split_strong_component_is_not_maximal()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "a")]);
        var split = new ConnectedComponentsResult<string>([["a"], ["b"]], new Dictionary<string, int> { ["a"] = 0, ["b"] = 1 });

        var violation = Assert.Single(split.Verify(graph, ComponentKind.Strong).Violations);

        Assert.Equal(CertificateViolationKind.NotMaximal, violation.Kind);
        Assert.Equal(["a", "b"], violation.Vertices);
    }

    [Fact]
    public void A_joining_edge_added_later_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        var result = graph.ConnectedComponents();
        graph.AddEdge(new Edge<string>("b", "c"));

        var violation = Assert.Single(result.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.NotMaximal, violation.Kind);
    }

    [Fact]
    public void A_disconnected_component_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        var merged = new ConnectedComponentsResult<string>([["a", "b", "c", "d"]], new Dictionary<string, int> { ["a"] = 0, ["b"] = 0, ["c"] = 0, ["d"] = 0 });

        var violation = Assert.Single(merged.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.NotConnected, violation.Kind);
        Assert.Equal(["a", "c", "d"], violation.Vertices);
    }

    [Fact]
    public void Overlapping_and_missing_vertices_are_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        var broken = new ConnectedComponentsResult<string>([["a", "b"], ["b", "c"]], new Dictionary<string, int>());

        var violations = broken.Verify(graph).Violations;

        Assert.All(violations, v => Assert.Equal(CertificateViolationKind.Partition, v.Kind));
        Assert.Contains(violations, v => v.Vertices.SequenceEqual(["b"]));
        Assert.Contains(violations, v => v.Vertices.SequenceEqual(["d"]));
    }

    [Fact]
    public void Arguments_are_validated()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);
        var other = Graph.CreateDirected<string>([("x", "y")]);
        var components = graph.WeaklyConnectedComponents();

        Assert.Throws<ArgumentNullException>(() => graph.TopologicalSort().Verify((IReadOnlyDirectedGraph<string, Edge<string>>)null!));
        Assert.Throws<ArgumentException>(() => graph.TopologicalSort().Verify(other));
        Assert.Throws<ArgumentException>(() => components.Verify(other, ComponentKind.Weak));
        Assert.Throws<ArgumentOutOfRangeException>(() => components.Verify(graph, (ComponentKind)7));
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
    public void Random_structure_results_verify(int seed)
    {
        var shape = GraphShape.Create(seed);
        var directed = shape.ToDirected(VertexKinds.Struct);
        var undirected = shape.ToUndirected(VertexKinds.Struct);

        Assert.True(directed.TopologicalSort().Verify(directed).IsValid);
        Assert.True(directed.WeaklyConnectedComponents().Verify(directed, ComponentKind.Weak).IsValid);
        Assert.True(directed.StronglyConnectedComponents().Verify(directed, ComponentKind.Strong).IsValid);
        Assert.True(undirected.ConnectedComponents().Verify(undirected).IsValid);
    }
}
