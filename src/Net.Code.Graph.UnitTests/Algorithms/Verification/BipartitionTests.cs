using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class BipartitionTests
{
    [Fact]
    public void An_even_cycle_is_bipartite()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a")]);

        var result = graph.Bipartition();

        Assert.True(result.IsBipartite);
        Assert.Equal(["a", "c"], result.Left);
        Assert.Equal(["b", "d"], result.Right);
        Assert.Empty(result.OddCycle);
    }

    [Fact]
    public void A_triangle_has_an_odd_cycle()
    {
        var graph = Graph.CreateUndirected<string>([("x", "a"), ("a", "b"), ("b", "c"), ("c", "a")]);

        var result = graph.Bipartition();

        Assert.False(result.IsBipartite);
        Assert.Empty(result.Left);
        Assert.Empty(result.Right);
        AssertRotationOfEitherDirection(["a", "b", "c"], result.OddCycle);
    }

    [Fact]
    public void A_self_loop_is_an_odd_cycle_of_one_vertex()
    {
        var graph = Graph.CreateUndirected<string>([("b", "a"), ("a", "a")]);

        var result = graph.Bipartition();

        Assert.False(result.IsBipartite);
        Assert.Equal(["a"], result.OddCycle);
    }

    [Fact]
    public void Parallel_edges_do_not_make_a_graph_odd()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("a", "b"), ("b", "c")]);

        var result = graph.Bipartition();

        Assert.True(result.IsBipartite);
        Assert.Equal(["a", "c"], result.Left);
    }

    [Fact]
    public void Every_component_starts_on_the_left_in_vertex_order()
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertex("lonely");
        graph.AddEdge(new Edge<string>("q", "p"));
        graph.AddEdge(new Edge<string>("r", "q"));

        var result = graph.Bipartition();

        Assert.Equal(["lonely", "q"], result.Left);
        Assert.Equal(["p", "r"], result.Right);
        Assert.Equal(result.Left, graph.Bipartition().Left);
    }

    [Fact]
    public void An_odd_cycle_in_a_later_component_is_found()
    {
        var graph = Graph.CreateUndirected<int>([(1, 2), (3, 4), (4, 5), (5, 6), (6, 7), (7, 3)]);

        var result = graph.Bipartition();

        Assert.False(result.IsBipartite);
        Assert.Equal(5, result.OddCycle.Count);
        Assert.Equal([3, 4, 5, 6, 7], result.OddCycle.Order());
    }

    [Fact]
    public void A_bipartition_is_proved_and_an_odd_cycle_is_witnessed()
    {
        var even = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a")]);
        var triangle = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);

        var bipartite = even.Bipartition().Verify(even);
        var odd = triangle.Bipartition().Verify(triangle);

        Assert.True(bipartite.IsValid);
        Assert.Equal(CertificateClaim.Optimal, bipartite.Claim);
        Assert.True(odd.IsValid);
        Assert.Equal(CertificateClaim.Witnessed, odd.Claim);
    }

    [Fact]
    public void An_edge_added_inside_a_side_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        var result = graph.Bipartition();
        graph.AddEdge(new Edge<string>("a", "c"));

        var violation = Assert.Single(result.Verify(graph).Violations);

        Assert.Equal(CertificateViolationKind.SameSide, violation.Kind);
        Assert.Equal([new Edge<string>("a", "c")], violation.Edges);
    }

    [Fact]
    public void A_tampered_odd_cycle_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a"), ("a", "c")]);
        var even = new BipartitionResult<string>(false, [], [], ["a", "b", "c", "d"]);
        var broken = new BipartitionResult<string>(false, [], [], ["a", "b", "d"]);

        Assert.Equal(CertificateViolationKind.CycleProperty, Assert.Single(even.Verify(graph).Violations).Kind);
        Assert.Equal(CertificateViolationKind.NotACycle, Assert.Single(broken.Verify(graph).Violations).Kind);
    }

    [Fact]
    public void A_partition_that_misses_or_repeats_a_vertex_is_reported()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("c", "d")]);
        var tampered = new BipartitionResult<string>(true, ["a", "c"], ["b", "c"], []);

        var violations = tampered.Verify(graph).Violations;

        Assert.Contains(violations, v => v.Kind == CertificateViolationKind.Partition && v.Vertices.SequenceEqual(["c"]));
        Assert.Contains(violations, v => v.Kind == CertificateViolationKind.Partition && v.Vertices.SequenceEqual(["d"]));
    }

    [Fact]
    public void Arguments_are_validated()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);
        var other = Graph.CreateUndirected<string>([("x", "y")]);

        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<string, Edge<string>>)null!).Bipartition());
        Assert.Throws<ArgumentNullException>(() => graph.Bipartition().Verify((IReadOnlyUndirectedGraph<string, Edge<string>>)null!));
        Assert.Throws<ArgumentException>(() => graph.Bipartition().Verify(other));
    }

    [Fact]
    public void Deep_graphs_do_not_overflow_the_stack()
    {
        const int length = 200_001;
        var graph = Graph.CreateUndirected<int>([.. Enumerable.Range(0, length - 1).Select(i => (i, i + 1)), (length - 1, 0)]);

        var result = graph.Bipartition();

        Assert.False(result.IsBipartite);
        Assert.Equal(length, result.OddCycle.Count);
        Assert.True(result.Verify(graph).IsValid);
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 300; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Random_graphs_get_a_verified_answer_that_agrees_with_coloring_by_partition(int seed)
    {
        var (bipartiteShape, leftCount) = GraphShape.Bipartite(seed);
        foreach (var graph in new[] { bipartiteShape.ToUndirected(VertexKinds.Int), GraphShape.Create(seed).ToUndirected(VertexKinds.Int) })
        {
            var result = graph.Bipartition();
            var verification = result.Verify(graph);

            Assert.True(verification.IsValid, verification.ToString());
            Assert.Equal(result.IsBipartite ? CertificateClaim.Optimal : CertificateClaim.Witnessed, verification.Claim);
            Assert.Equal(result.IsBipartite, result.OddCycle.Count == 0);
            Assert.True(result.OddCycle.Count % 2 == 1 || result.IsBipartite);
            Assert.Equal(result.OddCycle.Count, result.OddCycle.Distinct().Count());
        }

        var known = bipartiteShape.ToUndirected(VertexKinds.Int);
        if (known.Edges.All(edge => (edge.Source / 3 < leftCount) != (edge.Target / 3 < leftCount)))
        {
            Assert.True(known.Bipartition().IsBipartite);
        }
    }

    private static void AssertRotationOfEitherDirection<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        var start = actual.ToList().IndexOf(expected[0]);
        Assert.True(start >= 0, "The cycle does not contain the expected first vertex.");
        IReadOnlyList<T> rotated = [.. actual.Skip(start), .. actual.Take(start)];
        IReadOnlyList<T> reversed = [rotated[0], .. rotated.Skip(1).Reverse()];
        Assert.True(rotated.SequenceEqual(expected) || reversed.SequenceEqual(expected), $"[{string.Join(", ", actual)}] is not a rotation of [{string.Join(", ", expected)}].");
    }
}
