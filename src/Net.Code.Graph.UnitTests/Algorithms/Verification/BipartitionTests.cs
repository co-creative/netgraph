using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class BipartitionTests
{
    [Test]
    public async Task An_even_cycle_is_bipartite()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a")]);

        var result = graph.Bipartition();

        await Assert.That(result.IsBipartite).IsTrue();
        await Assert.That(result.Left).IsEquivalentTo(["a", "c"], CollectionOrdering.Matching);
        await Assert.That(result.Right).IsEquivalentTo(["b", "d"], CollectionOrdering.Matching);
        await Assert.That(result.OddCycle).IsEmpty();
    }

    [Test]
    public async Task A_triangle_has_an_odd_cycle()
    {
        var graph = Graph.CreateUndirected<string>([("x", "a"), ("a", "b"), ("b", "c"), ("c", "a")]);

        var result = graph.Bipartition();

        await Assert.That(result.IsBipartite).IsFalse();
        await Assert.That(result.Left).IsEmpty();
        await Assert.That(result.Right).IsEmpty();
        await AssertRotationOfEitherDirection(["a", "b", "c"], result.OddCycle);
    }

    [Test]
    public async Task A_self_loop_is_an_odd_cycle_of_one_vertex()
    {
        var graph = Graph.CreateUndirected<string>([("b", "a"), ("a", "a")]);

        var result = graph.Bipartition();

        await Assert.That(result.IsBipartite).IsFalse();
        await Assert.That(result.OddCycle).IsEquivalentTo(["a"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parallel_edges_do_not_make_a_graph_odd()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("a", "b"), ("b", "c")]);

        var result = graph.Bipartition();

        await Assert.That(result.IsBipartite).IsTrue();
        await Assert.That(result.Left).IsEquivalentTo(["a", "c"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Every_component_starts_on_the_left_in_vertex_order()
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertex("lonely");
        graph.AddEdge(new Edge<string>("q", "p"));
        graph.AddEdge(new Edge<string>("r", "q"));

        var result = graph.Bipartition();

        await Assert.That(result.Left).IsEquivalentTo(["lonely", "q"], CollectionOrdering.Matching);
        await Assert.That(result.Right).IsEquivalentTo(["p", "r"], CollectionOrdering.Matching);
        await Assert.That(graph.Bipartition().Left).IsEquivalentTo(result.Left, CollectionOrdering.Matching);
    }

    [Test]
    public async Task An_odd_cycle_in_a_later_component_is_found()
    {
        var graph = Graph.CreateUndirected<int>([(1, 2), (3, 4), (4, 5), (5, 6), (6, 7), (7, 3)]);

        var result = graph.Bipartition();

        await Assert.That(result.IsBipartite).IsFalse();
        await Assert.That(result.OddCycle.Count).IsEqualTo(5);
        await Assert.That(result.OddCycle.Order()).IsEquivalentTo([3, 4, 5, 6, 7], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_bipartition_is_proved_and_an_odd_cycle_is_witnessed()
    {
        var even = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a")]);
        var triangle = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);

        var bipartite = even.Bipartition().Verify(even);
        var odd = triangle.Bipartition().Verify(triangle);

        await Assert.That(bipartite.IsValid).IsTrue();
        await Assert.That(bipartite.Claim).IsEqualTo(CertificateClaim.Optimal);
        await Assert.That(odd.IsValid).IsTrue();
        await Assert.That(odd.Claim).IsEqualTo(CertificateClaim.Witnessed);
    }

    [Test]
    public async Task An_edge_added_inside_a_side_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var result = graph.Bipartition();
        graph.AddEdge(new Edge<string>("a", "c"));

        var violation = await Assert.That(result.Verify(graph).Violations).HasSingleItem();

        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.SameSide);
        await Assert.That(violation.Edges).IsEquivalentTo([new Edge<string>("a", "c")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_tampered_odd_cycle_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a"), ("a", "c")]);
        var even = new BipartitionResult<string>(false, [], [], ["a", "b", "c", "d"]);
        var broken = new BipartitionResult<string>(false, [], [], ["a", "b", "d"]);

        await Assert.That((await Assert.That(even.Verify(graph).Violations).HasSingleItem()).Kind).IsEqualTo(CertificateViolationKind.CycleProperty);
        await Assert.That((await Assert.That(broken.Verify(graph).Violations).HasSingleItem()).Kind).IsEqualTo(CertificateViolationKind.NotACycle);
    }

    [Test]
    public async Task A_partition_that_misses_or_repeats_a_vertex_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        var tampered = new BipartitionResult<string>(true, ["a", "c"], ["b", "c"], []);

        var violations = tampered.Verify(graph).Violations;

        await Assert.That(violations).Contains(v => v.Kind == CertificateViolationKind.Partition && v.Vertices.SequenceEqual(["c"]));
        await Assert.That(violations).Contains(v => v.Kind == CertificateViolationKind.Partition && v.Vertices.SequenceEqual(["d"]));
    }

    [Test]
    public void Arguments_are_validated()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);
        var other = Graph.CreateUndirected<string>([("x", "y")]);

        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<string, Edge<string>>)null!).Bipartition());
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.Bipartition().Verify((IReadOnlyUndirectedGraph<string, Edge<string>>)null!));
        Assert.ThrowsExactly<ArgumentException>(() => graph.Bipartition().Verify(other));
    }

    [Test]
    public async Task Deep_graphs_do_not_overflow_the_stack()
    {
        const int length = 200_001;
        var graph = Graph.CreateUndirected<int>([.. Enumerable.Range(0, length - 1).Select(i => (i, i + 1)), (length - 1, 0)]);

        var result = graph.Bipartition();

        await Assert.That(result.IsBipartite).IsFalse();
        await Assert.That(result.OddCycle.Count).IsEqualTo(length);
        await Assert.That(result.Verify(graph).IsValid).IsTrue();
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 300; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Random_graphs_get_a_verified_answer_that_agrees_with_coloring_by_partition(int seed)
    {
        var (bipartiteShape, leftCount) = GraphShape.Bipartite(seed);
        foreach (var graph in new[] { bipartiteShape.ToUndirected(VertexKinds.Int), GraphShape.Create(seed).ToUndirected(VertexKinds.Int) })
        {
            var result = graph.Bipartition();
            var verification = result.Verify(graph);

            await Assert.That(verification.IsValid).IsTrue();
            await Assert.That(verification.Claim).IsEqualTo(result.IsBipartite ? CertificateClaim.Optimal : CertificateClaim.Witnessed);
            await Assert.That(result.OddCycle.Count == 0).IsEqualTo(result.IsBipartite);
            await Assert.That(result.OddCycle.Count % 2 == 1 || result.IsBipartite).IsTrue();
            await Assert.That(result.OddCycle.Distinct().Count()).IsEqualTo(result.OddCycle.Count);
        }

        var known = bipartiteShape.ToUndirected(VertexKinds.Int);
        if (known.Edges.All(edge => (edge.Source / 3 < leftCount) != (edge.Target / 3 < leftCount)))
        {
            await Assert.That(known.Bipartition().IsBipartite).IsTrue();
        }
    }

    private static async Task AssertRotationOfEitherDirection<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        await Assert.That(actual.Count).IsEqualTo(expected.Count);
        var start = actual.ToList().IndexOf(expected[0]);
        await Assert.That(start >= 0).IsTrue().Because("The cycle does not contain the expected first vertex.");
        IReadOnlyList<T> rotated = [.. actual.Skip(start), .. actual.Take(start)];
        IReadOnlyList<T> reversed = [rotated[0], .. rotated.Skip(1).Reverse()];
        await Assert.That(rotated.SequenceEqual(expected) || reversed.SequenceEqual(expected)).IsTrue().Because($"[{string.Join(", ", actual)}] is not a rotation of [{string.Join(", ", expected)}].");
    }
}
