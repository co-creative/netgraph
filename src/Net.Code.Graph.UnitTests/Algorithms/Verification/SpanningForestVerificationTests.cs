using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class SpanningForestVerificationTests
{
    private readonly record struct Link(string Source, string Target, int Weight) : IEdge<string>;

    private static readonly Link Ab = new("a", "b", 1);
    private static readonly Link Bc = new("b", "c", 2);
    private static readonly Link Ac = new("a", "c", 3);

    private static UndirectedGraph<string, Link> Triangle() => Graph.CreateUndirected<string, Link>([Ab, Bc, Ac]);

    [Fact]
    public void Kruskal_and_prim_forests_are_proved_minimum()
    {
        var graph = Triangle();
        graph.AddEdge(new Link("x", "y", -4));
        graph.AddVertex("z");

        var kruskal = graph.KruskalMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight);
        var prim = graph.PrimMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight);

        Assert.True(kruskal.IsValid, kruskal.ToString());
        Assert.True(prim.IsValid, prim.ToString());
        Assert.Equal(CertificateClaim.Optimal, kruskal.Claim);
    }

    [Fact]
    public void A_forest_edge_swapped_for_a_heavier_one_is_reported()
    {
        var graph = Triangle();
        var swapped = new MinimumSpanningForestResult<string, Link, int>([Ab, Ac], 4, 1, 3);

        var violation = Assert.Single(swapped.Verify(graph, e => e.Weight).Violations);

        Assert.Equal(CertificateViolationKind.CycleRule, violation.Kind);
        Assert.Equal([Bc, Ac], violation.Edges);
    }

    [Fact]
    public void A_weight_lowered_after_the_computation_is_reported()
    {
        var graph = Triangle();
        var result = graph.KruskalMinimumSpanningForest(e => e.Weight);

        var violation = Assert.Single(result.Verify(graph, e => e == Ac ? 0 : e.Weight).Violations);

        Assert.Equal(CertificateViolationKind.CycleRule, violation.Kind);
        Assert.Equal([Ac, Bc], violation.Edges);
    }

    [Fact]
    public void A_cycle_in_the_forest_is_reported()
    {
        var graph = Triangle();
        var cyclic = new MinimumSpanningForestResult<string, Link, int>([Ab, Bc, Ac], 6, 0, 3);

        var violations = cyclic.Verify(graph, e => e.Weight).Violations;

        Assert.Contains(violations, v => v.Kind == CertificateViolationKind.NotAForest && v.Edges.SequenceEqual([Ac]));
    }

    [Fact]
    public void A_forest_that_does_not_span_is_reported()
    {
        var graph = Triangle();
        var partial = new MinimumSpanningForestResult<string, Link, int>([Ab], 1, 2, 3);

        var violations = partial.Verify(graph, e => e.Weight).Violations;

        Assert.Equal(2, violations.Count);
        Assert.All(violations, v => Assert.Equal(CertificateViolationKind.NotAForest, v.Kind));
    }

    [Fact]
    public void Wrong_totals_are_reported()
    {
        var graph = Triangle();
        var wrong = new MinimumSpanningForestResult<string, Link, int>([Ab, Bc], 5, 2, 3);

        var violations = wrong.Verify(graph, e => e.Weight).Violations;

        Assert.Equal(2, violations.Count);
        Assert.All(violations, v => Assert.Equal(CertificateViolationKind.Value, v.Kind));
    }

    [Fact]
    public void Deep_forests_are_checked_without_recursion()
    {
        const int length = 100_000;
        var graph = Graph.CreateUndirected<int, WEdge<int>>([.. Enumerable.Range(0, length - 1).Select(i => new WEdge<int>(i, i + 1, 1, i))]);
        graph.AddEdge(new WEdge<int>(0, length - 1, 1, length));

        var verification = graph.KruskalMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight);

        Assert.True(verification.IsValid);
    }

    [Fact]
    public void Arguments_are_validated()
    {
        var graph = Triangle();
        var result = graph.KruskalMinimumSpanningForest(e => e.Weight);
        var other = Graph.CreateUndirected<string, Link>([new("x", "y", 1)]);

        Assert.Throws<ArgumentNullException>(() => result.Verify(null!, e => e.Weight));
        Assert.Throws<ArgumentNullException>(() => result.Verify(graph, null!));
        Assert.Throws<ArgumentException>(() => result.Verify(other, e => e.Weight));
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
    public void Random_forests_verify_with_integer_and_double_weights(int seed)
    {
        var graph = GraphShape.Create(seed).ToUndirected(VertexKinds.Class);
        double Real(WEdge<Node> edge) => (edge.Weight * 0.1) - 0.15;

        Assert.True(graph.KruskalMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight).IsValid);
        Assert.True(graph.PrimMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight).IsValid);
        Assert.True(graph.KruskalMinimumSpanningForest(Real).Verify(graph, Real).IsValid);
        Assert.True(graph.PrimMinimumSpanningForest(Real).Verify(graph, Real).IsValid);
    }
}
