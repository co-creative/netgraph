using Net.Code.Graph.Algorithms.Coloring;
using Net.Code.Graph.Algorithms.Isomorphism;
using Net.Code.Graph.Algorithms.Matching;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class MatchingColoringIsomorphismVerificationTests
{
    [Fact]
    public void Hopcroft_karp_matching_is_proved_maximum_by_its_cover()
    {
        var graph = Graph.CreateUndirected<string>([("l1", "r1"), ("l2", "r1"), ("l3", "r1"), ("l3", "r2")]);

        var result = graph.HopcroftKarpMaximumBipartiteMatching(v => v.StartsWith('l'));
        var verification = result.Verify(graph);

        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
        Assert.Equal(result.Size, result.VertexCover!.Count);
    }

    [Fact]
    public void Greedy_matching_is_only_feasible()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d")]);

        var verification = graph.GreedyMaximalMatching().Verify(graph);

        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Feasible, verification.Claim);
    }

    [Fact]
    public void Matched_edges_that_share_a_vertex_are_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var tampered = new MatchingResult<string, Edge<string>>([new("a", "b"), new("b", "c")], ["a", "b", "b", "c"], vertexCover: null);

        var violation = Assert.Single(tampered.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.SharedVertex, violation.Kind);
        Assert.Equal(["b"], violation.Vertices);
    }

    [Fact]
    public void A_cover_that_misses_an_edge_added_later_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("l1", "r1"), ("l2", "r2")]);
        var result = graph.HopcroftKarpMaximumBipartiteMatching(v => v.StartsWith('l'));
        graph.AddEdge(new Edge<string>("l3", "r3"));

        var violation = Assert.Single(result.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.Cover, violation.Kind);
        Assert.Equal([new Edge<string>("l3", "r3")], violation.Edges);
    }

    [Fact]
    public void A_cover_larger_than_the_matching_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("l1", "r1"), ("l2", "r1")]);
        var tampered = new MatchingResult<string, Edge<string>>([new("l1", "r1")], ["l1", "r1"], ["l1", "l2"]);

        var violation = Assert.Single(tampered.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.Cover, violation.Kind);
    }

    [Fact]
    public void Greedy_coloring_is_only_feasible()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var verification = graph.GreedyColoring().Verify(graph);

        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Feasible, verification.Claim);
    }

    [Fact]
    public void Adjacent_vertices_with_the_same_color_are_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var result = graph.GreedyColoring();
        graph.AddEdge(new Edge<string>("a", "c"));

        var violation = Assert.Single(result.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.Coloring, violation.Kind);
        Assert.Equal(["a", "c"], violation.Vertices);
    }

    [Fact]
    public void Uncolored_vertices_are_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);
        var tampered = new GraphColoringResult<string>(new Dictionary<string, int> { ["a"] = 0, ["b"] = 3 }, 2);

        var violation = Assert.Single(tampered.Verify(graph).Violations);

        Assert.Equal(["b"], violation.Vertices);
    }

    [Fact]
    public void An_isomorphism_mapping_is_witnessed()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("a", "b")]);
        var other = Graph.CreateDirected<string>([("y", "z"), ("x", "y"), ("z", "x"), ("x", "y")]);

        var verification = graph.FindIsomorphism(other).Verify(graph, other);

        Assert.True(verification.IsValid, verification.ToString());
        Assert.Equal(CertificateClaim.Witnessed, verification.Claim);
    }

    [Fact]
    public void An_undirected_isomorphism_mapping_is_witnessed()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var other = Graph.CreateUndirected<string>([("z", "y"), ("x", "y")]);

        var verification = graph.FindIsomorphism(other).Verify(graph, other);

        Assert.True(verification.IsValid);
    }

    [Fact]
    public void Not_isomorphic_is_unverifiable_and_never_valid()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var other = Graph.CreateUndirected<string>([("x", "y"), ("y", "z"), ("z", "x")]);

        var verification = graph.FindIsomorphism(other).Verify(graph, other);

        Assert.False(verification.IsValid);
        Assert.Equal(CertificateClaim.Unverifiable, verification.Claim);
        Assert.Equal(CertificateViolationKind.NoCertificate, Assert.Single(verification.Violations).Kind);
    }

    [Fact]
    public void A_mapping_that_does_not_preserve_edges_is_reported()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);
        var other = Graph.CreateDirected<string>([("x", "y"), ("y", "z")]);
        var tampered = new IsomorphismResult<string>(new Dictionary<string, string> { ["a"] = "x", ["b"] = "z", ["c"] = "y" });

        var violations = tampered.Verify(graph, other).Violations;

        Assert.NotEmpty(violations);
        Assert.All(violations, v => Assert.Equal(CertificateViolationKind.Mapping, v.Kind));
    }

    [Fact]
    public void A_mapping_that_is_not_a_bijection_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);
        var other = Graph.CreateUndirected<string>([("x", "y")]);
        var tampered = new IsomorphismResult<string>(new Dictionary<string, string> { ["a"] = "x", ["b"] = "x" });

        var violations = tampered.Verify(graph, other).Violations;

        Assert.Contains(violations, v => v.Vertices.SequenceEqual(["a", "b"]));
        Assert.Contains(violations, v => v.Vertices.SequenceEqual(["y"]));
    }

    [Fact]
    public void Arguments_are_validated()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);
        var other = Graph.CreateUndirected<string>([("x", "y")]);
        var isomorphism = graph.FindIsomorphism(other);

        Assert.Throws<ArgumentNullException>(() => ((MatchingResult<string, Edge<string>>)null!).Verify(graph));
        Assert.Throws<ArgumentNullException>(() => graph.GreedyMaximalMatching().Verify(null!));
        Assert.Throws<ArgumentException>(() => graph.GreedyMaximalMatching().Verify(other));
        Assert.Throws<ArgumentException>(() => graph.GreedyColoring().Verify(other));
        Assert.Throws<ArgumentNullException>(() => isomorphism.Verify(graph, (IReadOnlyUndirectedGraph<string, Edge<string>>)null!));
        Assert.Throws<ArgumentException>(() => isomorphism.Verify(other, graph));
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
    public void Random_results_verify(int seed)
    {
        var (bipartite, leftCount) = GraphShape.Bipartite(seed);
        var graph = bipartite.ToUndirected(VertexKinds.Int);
        bool IsLeft(int vertex) => vertex / 3 < leftCount;
        if (!graph.Edges.Any(edge => IsLeft(edge.Source) == IsLeft(edge.Target)))
        {
            Assert.Equal(CertificateClaim.Optimal, AssertValid(graph.HopcroftKarpMaximumBipartiteMatching(IsLeft).Verify(graph)));
        }

        var shape = GraphShape.Create(seed);
        var undirected = shape.ToUndirected(VertexKinds.String);
        Assert.Equal(CertificateClaim.Feasible, AssertValid(undirected.GreedyMaximalMatching().Verify(undirected)));
        var loopless = shape.WithoutSelfLoops().ToUndirected(VertexKinds.String);
        Assert.Equal(CertificateClaim.Feasible, AssertValid(loopless.GreedyColoring().Verify(loopless)));
    }

    private static CertificateClaim AssertValid<TVertex, TEdge>(VerificationResult<TVertex, TEdge> verification)
    {
        Assert.True(verification.IsValid, verification.ToString());
        return verification.Claim;
    }
}
