using Net.Code.Graph.Algorithms.Coloring;
using Net.Code.Graph.Algorithms.Isomorphism;
using Net.Code.Graph.Algorithms.Matching;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class MatchingColoringIsomorphismVerificationTests
{
    [Test]
    public async Task Hopcroft_karp_matching_is_proved_maximum_by_its_cover()
    {
        var graph = Graph.CreateUndirected<string>([("l1", "r1"), ("l2", "r1"), ("l3", "r1"), ("l3", "r2")]);

        var result = graph.HopcroftKarpMaximumBipartiteMatching(v => v.StartsWith('l'));
        var verification = result.Verify(graph);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Optimal);
        await Assert.That(result.VertexCover!.Count).IsEqualTo(result.Size);
    }

    [Test]
    public async Task Greedy_matching_is_only_feasible()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d")]);

        var verification = graph.GreedyMaximalMatching().Verify(graph);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Feasible);
    }

    [Test]
    public async Task Matched_edges_that_share_a_vertex_are_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var tampered = new MatchingResult<string, Edge<string>>([new("a", "b"), new("b", "c")], ["a", "b", "b", "c"], vertexCover: null);

        var violation = await Assert.That(tampered.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.SharedVertex);
        await Assert.That(violation.Vertices).IsEquivalentTo(["b"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_cover_that_misses_an_edge_added_later_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("l1", "r1"), ("l2", "r2")]);
        var result = graph.HopcroftKarpMaximumBipartiteMatching(v => v.StartsWith('l'));
        graph.AddEdge(new Edge<string>("l3", "r3"));

        var violation = await Assert.That(result.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.Cover);
        await Assert.That(violation.Edges).IsEquivalentTo([new Edge<string>("l3", "r3")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_cover_larger_than_the_matching_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("l1", "r1"), ("l2", "r1")]);
        var tampered = new MatchingResult<string, Edge<string>>([new("l1", "r1")], ["l1", "r1"], ["l1", "l2"]);

        var violation = await Assert.That(tampered.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.Cover);
    }

    [Test]
    public async Task Greedy_coloring_is_only_feasible()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var verification = graph.GreedyColoring().Verify(graph);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Feasible);
    }

    [Test]
    public async Task Adjacent_vertices_with_the_same_color_are_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var result = graph.GreedyColoring();
        graph.AddEdge(new Edge<string>("a", "c"));

        var violation = await Assert.That(result.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.Coloring);
        await Assert.That(violation.Vertices).IsEquivalentTo(["a", "c"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Uncolored_vertices_are_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);
        var tampered = new GraphColoringResult<string>(new Dictionary<string, int> { ["a"] = 0, ["b"] = 3 }, 2);

        var violation = await Assert.That(tampered.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Vertices).IsEquivalentTo(["b"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task An_isomorphism_mapping_is_witnessed()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("a", "b")]);
        var other = Graph.CreateDirected<string>([("y", "z"), ("x", "y"), ("z", "x"), ("x", "y")]);

        var verification = graph.FindIsomorphism(other).Verify(graph, other);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Witnessed);
    }

    [Test]
    public async Task An_undirected_isomorphism_mapping_is_witnessed()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var other = Graph.CreateUndirected<string>([("z", "y"), ("x", "y")]);

        var verification = graph.FindIsomorphism(other).Verify(graph, other);

        await Assert.That(verification.IsValid).IsTrue();
    }

    [Test]
    public async Task Not_isomorphic_is_unverifiable_and_never_valid()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var other = Graph.CreateUndirected<string>([("x", "y"), ("y", "z"), ("z", "x")]);

        var verification = graph.FindIsomorphism(other).Verify(graph, other);

        await Assert.That(verification.IsValid).IsFalse();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Unverifiable);
        await Assert.That((await Assert.That(verification.Violations).HasSingleItem()).Kind).IsEqualTo(CertificateViolationKind.NoCertificate);
    }

    [Test]
    public async Task A_mapping_that_does_not_preserve_edges_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);
        var other = Graph.CreateDirected<string>([("x", "y"), ("y", "z")]);
        var tampered = new IsomorphismResult<string>(new Dictionary<string, string> { ["a"] = "x", ["b"] = "z", ["c"] = "y" });

        var violations = tampered.Verify(graph, other).Violations;

        await Assert.That(violations).IsNotEmpty();
        foreach (var v in violations)
        {
            await Assert.That(v.Kind).IsEqualTo(CertificateViolationKind.Mapping);
        }
    }

    [Test]
    public async Task A_mapping_that_is_not_a_bijection_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);
        var other = Graph.CreateUndirected<string>([("x", "y")]);
        var tampered = new IsomorphismResult<string>(new Dictionary<string, string> { ["a"] = "x", ["b"] = "x" });

        var violations = tampered.Verify(graph, other).Violations;

        await Assert.That(violations).Contains(v => v.Vertices.SequenceEqual(["a", "b"]));
        await Assert.That(violations).Contains(v => v.Vertices.SequenceEqual(["y"]));
    }

    [Test]
    public void Arguments_are_validated()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);
        var other = Graph.CreateUndirected<string>([("x", "y")]);
        var isomorphism = graph.FindIsomorphism(other);

        Assert.ThrowsExactly<ArgumentNullException>(() => ((MatchingResult<string, Edge<string>>)null!).Verify(graph));
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.GreedyMaximalMatching().Verify(null!));
        Assert.ThrowsExactly<ArgumentException>(() => graph.GreedyMaximalMatching().Verify(other));
        Assert.ThrowsExactly<ArgumentException>(() => graph.GreedyColoring().Verify(other));
        Assert.ThrowsExactly<ArgumentNullException>(() => isomorphism.Verify(graph, (IReadOnlyUndirectedGraph<string, Edge<string>>)null!));
        Assert.ThrowsExactly<ArgumentException>(() => isomorphism.Verify(other, graph));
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
    public async Task Random_results_verify(int seed)
    {
        var (bipartite, leftCount) = GraphShape.Bipartite(seed);
        var graph = bipartite.ToUndirected(VertexKinds.Int);
        bool IsLeft(int vertex) => vertex / 3 < leftCount;
        if (!graph.Edges.Any(edge => IsLeft(edge.Source) == IsLeft(edge.Target)))
        {
            await Assert.That(AssertValid(graph.HopcroftKarpMaximumBipartiteMatching(IsLeft).Verify(graph))).IsEqualTo(CertificateClaim.Optimal);
        }

        var shape = GraphShape.Create(seed);
        var undirected = shape.ToUndirected(VertexKinds.String);
        await Assert.That(AssertValid(undirected.GreedyMaximalMatching().Verify(undirected))).IsEqualTo(CertificateClaim.Feasible);
        var loopless = shape.WithoutSelfLoops().ToUndirected(VertexKinds.String);
        await Assert.That(AssertValid(loopless.GreedyColoring().Verify(loopless))).IsEqualTo(CertificateClaim.Feasible);
    }

    private static async Task<CertificateClaim> AssertValid<TVertex, TEdge>(VerificationResult<TVertex, TEdge> verification)
    {
        await Assert.That(verification.IsValid).IsTrue();
        return verification.Claim;
    }
}
