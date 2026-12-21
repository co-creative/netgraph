using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class StructureVerificationTests
{
    [Test]
    public async Task A_topological_order_is_proved()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c"), ("d", "c")]);

        var verification = graph.TopologicalSort().Verify(graph);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public async Task A_cyclic_dependency_is_witnessed()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var verification = graph.TopologicalSort().Verify(graph);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Witnessed);
    }

    [Test]
    public async Task An_edge_added_against_the_order_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);
        var result = graph.TopologicalSort();
        graph.AddEdge(new Edge<string>("c", "a"));

        var verification = result.Verify(graph);

        var violation = await Assert.That(verification.Violations).HasSingleItem();
        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.BackwardEdge);
        await Assert.That(violation.Edges).IsEquivalentTo([new Edge<string>("c", "a")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_vertex_missing_from_the_order_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);
        var result = graph.TopologicalSort();
        graph.AddVertex("z");

        var violation = await Assert.That(result.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.Partition);
        await Assert.That(violation.Vertices).IsEquivalentTo(["z"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_tampered_cycle_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);
        var tampered = new TopologicalSortResult<string>([], ["a", "b", "c"], ["a", "c", "b"]);

        var verification = tampered.Verify(graph);

        await Assert.That(verification.IsValid).IsFalse();
        foreach (var v in verification.Violations)
        {
            await Assert.That(v.Kind).IsEqualTo(CertificateViolationKind.NotACycle);
        }
        await Assert.That(verification.Violations.Count).IsEqualTo(3);
    }

    [Test]
    public async Task A_cyclic_result_without_a_cycle_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "a")]);
        var tampered = new TopologicalSortResult<string>([], ["a", "b"], []);

        var violation = await Assert.That(tampered.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.NotACycle);
    }

    [Test]
    public async Task Weak_strong_and_undirected_components_are_proved()
    {
        var directed = Graph.CreateDirected<string>([("a", "b"), ("b", "a"), ("b", "c"), ("d", "e")]);
        var undirected = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        undirected.AddVertex("e");

        await Assert.That(directed.WeaklyConnectedComponents().Verify(directed, ComponentKind.Weak).IsValid).IsTrue();
        await Assert.That(directed.StronglyConnectedComponents().Verify(directed, ComponentKind.Strong).IsValid).IsTrue();
        var verification = undirected.ConnectedComponents().Verify(undirected);
        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public async Task Strong_components_checked_as_weak_ones_are_not_maximal()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "a"), ("b", "c")]);

        var violation = await Assert.That(graph.StronglyConnectedComponents().Verify(graph, ComponentKind.Weak).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.NotMaximal);
        await Assert.That(violation.Edges).IsEquivalentTo([new Edge<string>("b", "c")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Weak_components_checked_as_strong_ones_are_not_strongly_connected()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);

        var violations = graph.WeaklyConnectedComponents().Verify(graph, ComponentKind.Strong).Violations;

        await Assert.That(violations).Contains(v => v.Kind == CertificateViolationKind.NotConnected);
    }

    [Test]
    public async Task A_split_strong_component_is_not_maximal()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "a")]);
        var split = new ConnectedComponentsResult<string>([["a"], ["b"]], new Dictionary<string, int> { ["a"] = 0, ["b"] = 1 });

        var violation = await Assert.That(split.Verify(graph, ComponentKind.Strong).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.NotMaximal);
        await Assert.That(violation.Vertices).IsEquivalentTo(["a", "b"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_joining_edge_added_later_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        var result = graph.ConnectedComponents();
        graph.AddEdge(new Edge<string>("b", "c"));

        var violation = await Assert.That(result.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.NotMaximal);
    }

    [Test]
    public async Task A_disconnected_component_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        var merged = new ConnectedComponentsResult<string>([["a", "b", "c", "d"]], new Dictionary<string, int> { ["a"] = 0, ["b"] = 0, ["c"] = 0, ["d"] = 0 });

        var violation = await Assert.That(merged.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.NotConnected);
        await Assert.That(violation.Vertices).IsEquivalentTo(["a", "c", "d"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Overlapping_and_missing_vertices_are_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        var broken = new ConnectedComponentsResult<string>([["a", "b"], ["b", "c"]], new Dictionary<string, int>());

        var violations = broken.Verify(graph).Violations;

        foreach (var v in violations)
        {
            await Assert.That(v.Kind).IsEqualTo(CertificateViolationKind.Partition);
        }
        await Assert.That(violations).Contains(v => v.Vertices.SequenceEqual(["b"]));
        await Assert.That(violations).Contains(v => v.Vertices.SequenceEqual(["d"]));
    }

    [Test]
    public void Arguments_are_validated()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);
        var other = Graph.CreateDirected<string>([("x", "y")]);
        var components = graph.WeaklyConnectedComponents();

        Assert.ThrowsExactly<ArgumentNullException>(() => graph.TopologicalSort().Verify((IReadOnlyDirectedGraph<string, Edge<string>>)null!));
        Assert.ThrowsExactly<ArgumentException>(() => graph.TopologicalSort().Verify(other));
        Assert.ThrowsExactly<ArgumentException>(() => components.Verify(other, ComponentKind.Weak));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => components.Verify(graph, (ComponentKind)7));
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
    public async Task Random_structure_results_verify(int seed)
    {
        var shape = GraphShape.Create(seed);
        var directed = shape.ToDirected(VertexKinds.Struct);
        var undirected = shape.ToUndirected(VertexKinds.Struct);

        await Assert.That(directed.TopologicalSort().Verify(directed).IsValid).IsTrue();
        await Assert.That(directed.WeaklyConnectedComponents().Verify(directed, ComponentKind.Weak).IsValid).IsTrue();
        await Assert.That(directed.StronglyConnectedComponents().Verify(directed, ComponentKind.Strong).IsValid).IsTrue();
        await Assert.That(undirected.ConnectedComponents().Verify(undirected).IsValid).IsTrue();
    }
}
