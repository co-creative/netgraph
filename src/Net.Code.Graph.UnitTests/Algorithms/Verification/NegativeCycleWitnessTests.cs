using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class NegativeCycleWitnessTests
{
    private readonly record struct Arc(string Source, string Target, int Weight) : IEdge<string>;

    [Fact]
    public void Bellman_ford_lists_the_edges_of_a_negative_cycle_in_order()
    {
        var bc = new Arc("B", "C", 1);
        var cd = new Arc("C", "D", 1);
        var db = new Arc("D", "B", -3);
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), bc, cd, db, new("D", "E", 1)]);

        var result = graph.BellmanFord("A", e => e.Weight);

        Assert.True(result.HasNegativeCycle);
        AssertRotationOf([bc, cd, db], result.NegativeCycle);
    }

    [Fact]
    public void Negative_cycle_vertices_keep_their_meaning()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), new("B", "C", 1), new("C", "D", 1), new("D", "B", -3), new("D", "E", 1)]);

        var result = graph.BellmanFord("A", e => e.Weight);

        // Endpoints of the edges that can still be relaxed after |V| - 1 rounds, in edge order.
        Assert.Equal(["B", "C"], result.NegativeCycleVertices);
    }

    [Fact]
    public void A_negative_self_loop_is_a_cycle_of_one_edge()
    {
        var loop = new Arc("B", "B", -1);
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), loop]);

        var result = graph.BellmanFord("A", e => e.Weight);

        Assert.Equal([loop], result.NegativeCycle);
    }

    [Fact]
    public void Without_a_reachable_negative_cycle_the_witness_is_empty()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), new("B", "C", -1), new("X", "Y", -1), new("Y", "X", -1)]);

        var result = graph.BellmanFord("A", e => e.Weight);

        Assert.False(result.HasNegativeCycle);
        Assert.Empty(result.NegativeCycle);
    }

    [Fact]
    public void Bellman_ford_distances_do_not_change_when_the_cycle_is_extracted()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), new("B", "C", 1), new("C", "D", 1), new("D", "B", -3)]);

        var result = graph.BellmanFord("A", e => e.Weight);

        // Three rounds over four vertices: the values after the last relaxation round.
        Assert.Equal(new Dictionary<string, int> { ["A"] = 0, ["B"] = -1, ["C"] = 1, ["D"] = 2 }, result.Distances);
    }

    [Fact]
    public void Floyd_warshall_lists_the_edges_of_a_negative_cycle_in_order()
    {
        var bc = new Arc("B", "C", 1);
        var cd = new Arc("C", "D", 1);
        var db = new Arc("D", "B", -3);
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), bc, cd, db]);

        var result = graph.FloydWarshall(e => e.Weight);

        Assert.True(result.HasNegativeCycle);
        AssertRotationOf([bc, cd, db], result.NegativeCycle);
    }

    [Fact]
    public void All_pairs_results_without_a_negative_cycle_have_an_empty_witness()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), new("B", "C", -1)]);

        Assert.Empty(graph.FloydWarshall(e => e.Weight).NegativeCycle);
        Assert.Empty(graph.Johnson(e => e.Weight).NegativeCycle);
    }

    [Fact]
    public void Johnson_still_rejects_a_negative_cycle()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), new("B", "A", -2)]);

        Assert.Throws<InvalidOperationException>(() => graph.Johnson(e => e.Weight));
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 200; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Every_reported_negative_cycle_is_closed_and_negative(int seed)
    {
        var graph = GraphShape.Create(seed, maxVertices: 12).ToDirected(VertexKinds.Int);
        int Weight(WEdge<int> edge) => edge.Weight - 2;

        foreach (var source in graph.Vertices)
        {
            var bellmanFord = graph.BellmanFord(source, Weight);
            Assert.Equal(bellmanFord.HasNegativeCycle, bellmanFord.NegativeCycle.Count > 0);
            if (bellmanFord.HasNegativeCycle)
            {
                AssertClosedNegativeCycle(bellmanFord.NegativeCycle, Weight);
                Assert.True(bellmanFord.IsReachable(bellmanFord.NegativeCycle[0].Source));
            }
        }

        var floydWarshall = graph.FloydWarshall(Weight);
        Assert.Equal(floydWarshall.HasNegativeCycle, floydWarshall.NegativeCycle.Count > 0);
        if (floydWarshall.HasNegativeCycle)
        {
            AssertClosedNegativeCycle(floydWarshall.NegativeCycle, Weight);
        }
    }

    [Fact]
    public void Floating_point_weights_give_a_closed_negative_cycle()
    {
        var graph = Graph.CreateDirected<string>([("A", "B"), ("B", "C"), ("C", "A"), ("C", "D")]);
        double Weight(Edge<string> edge) => edge.Target == "A" ? -0.30000000000000004 : 0.1;

        var bellmanFord = graph.BellmanFord("A", Weight);
        var floydWarshall = graph.FloydWarshall(Weight);

        AssertClosedNegativeCycle(bellmanFord.NegativeCycle, Weight);
        AssertClosedNegativeCycle(floydWarshall.NegativeCycle, Weight);
    }

    private static void AssertClosedNegativeCycle<TVertex, TEdge, TCost>(IReadOnlyList<TEdge> cycle, Func<TEdge, TCost> weight)
        where TEdge : IEdge<TVertex>
        where TCost : System.Numerics.INumber<TCost>
    {
        Assert.NotEmpty(cycle);
        var total = TCost.Zero;
        for (var i = 0; i < cycle.Count; i++)
        {
            Assert.Equal(cycle[i].Target, cycle[(i + 1) % cycle.Count].Source);
            total += weight(cycle[i]);
        }

        Assert.True(total < TCost.Zero, $"The cycle weighs {total}.");
    }

    private static void AssertClosedNegativeCycle(IReadOnlyList<WEdge<int>> cycle, Func<WEdge<int>, int> weight) =>
        AssertClosedNegativeCycle<int, WEdge<int>, int>(cycle, weight);

    private static void AssertClosedNegativeCycle(IReadOnlyList<Edge<string>> cycle, Func<Edge<string>, double> weight) =>
        AssertClosedNegativeCycle<string, Edge<string>, double>(cycle, weight);

    private static void AssertRotationOf<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        var start = actual.ToList().IndexOf(expected[0]);
        Assert.True(start >= 0, "The cycle does not contain the expected first edge.");
        Assert.Equal(expected, [.. actual.Skip(start), .. actual.Take(start)]);
    }
}
