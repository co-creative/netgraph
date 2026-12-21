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

    [Test]
    public async Task Kruskal_and_prim_forests_are_proved_minimum()
    {
        var graph = Triangle();
        graph.AddEdge(new Link("x", "y", -4));
        graph.AddVertex("z");

        var kruskal = graph.KruskalMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight);
        var prim = graph.PrimMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight);

        await Assert.That(kruskal.IsValid).IsTrue();
        await Assert.That(prim.IsValid).IsTrue();
        await Assert.That(kruskal.Claim).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public async Task A_forest_edge_swapped_for_a_heavier_one_is_reported()
    {
        var graph = Triangle();
        var swapped = new MinimumSpanningForestResult<string, Link, int>([Ab, Ac], 4, 1, 3);

        var violation = await Assert.That(swapped.Verify(graph, e => e.Weight).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.CycleRule);
        await Assert.That(violation.Edges).IsEquivalentTo([Bc, Ac], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_weight_lowered_after_the_computation_is_reported()
    {
        var graph = Triangle();
        var result = graph.KruskalMinimumSpanningForest(e => e.Weight);

        var violation = await Assert.That(result.Verify(graph, e => e == Ac ? 0 : e.Weight).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.CycleRule);
        await Assert.That(violation.Edges).IsEquivalentTo([Ac, Bc], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_cycle_in_the_forest_is_reported()
    {
        var graph = Triangle();
        var cyclic = new MinimumSpanningForestResult<string, Link, int>([Ab, Bc, Ac], 6, 0, 3);

        var violations = cyclic.Verify(graph, e => e.Weight).Violations;

        await Assert.That(violations).Contains(v => v.Kind == CertificateViolationKind.NotAForest && v.Edges.SequenceEqual([Ac]));
    }

    [Test]
    public async Task A_forest_that_does_not_span_is_reported()
    {
        var graph = Triangle();
        var partial = new MinimumSpanningForestResult<string, Link, int>([Ab], 1, 2, 3);

        var violations = partial.Verify(graph, e => e.Weight).Violations;

        await Assert.That(violations.Count).IsEqualTo(2);
        foreach (var v in violations)
        {
            await Assert.That(v.Kind).IsEqualTo(CertificateViolationKind.NotAForest);
        }
    }

    [Test]
    public async Task Wrong_totals_are_reported()
    {
        var graph = Triangle();
        var wrong = new MinimumSpanningForestResult<string, Link, int>([Ab, Bc], 5, 2, 3);

        var violations = wrong.Verify(graph, e => e.Weight).Violations;

        await Assert.That(violations.Count).IsEqualTo(2);
        foreach (var v in violations)
        {
            await Assert.That(v.Kind).IsEqualTo(CertificateViolationKind.Value);
        }
    }

    [Test]
    public async Task Deep_forests_are_checked_without_recursion()
    {
        const int length = 100_000;
        var graph = Graph.CreateUndirected<int, WEdge<int>>([.. Enumerable.Range(0, length - 1).Select(i => new WEdge<int>(i, i + 1, 1, i))]);
        graph.AddEdge(new WEdge<int>(0, length - 1, 1, length));

        var verification = graph.KruskalMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight);

        await Assert.That(verification.IsValid).IsTrue();
    }

    [Test]
    public void Arguments_are_validated()
    {
        var graph = Triangle();
        var result = graph.KruskalMinimumSpanningForest(e => e.Weight);
        var other = Graph.CreateUndirected<string, Link>([new("x", "y", 1)]);

        Assert.ThrowsExactly<ArgumentNullException>(() => result.Verify(null!, e => e.Weight));
        Assert.ThrowsExactly<ArgumentNullException>(() => result.Verify(graph, null!));
        Assert.ThrowsExactly<ArgumentException>(() => result.Verify(other, e => e.Weight));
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
    public async Task Random_forests_verify_with_integer_and_double_weights(int seed)
    {
        var graph = GraphShape.Create(seed).ToUndirected(VertexKinds.Class);
        double Real(WEdge<Node> edge) => (edge.Weight * 0.1) - 0.15;

        await Assert.That(graph.KruskalMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight).IsValid).IsTrue();
        await Assert.That(graph.PrimMinimumSpanningForest(e => e.Weight).Verify(graph, e => e.Weight).IsValid).IsTrue();
        await Assert.That(graph.KruskalMinimumSpanningForest(Real).Verify(graph, Real).IsValid).IsTrue();
        await Assert.That(graph.PrimMinimumSpanningForest(Real).Verify(graph, Real).IsValid).IsTrue();
    }
}
