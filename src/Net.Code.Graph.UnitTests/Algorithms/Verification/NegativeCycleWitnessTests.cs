using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class NegativeCycleWitnessTests
{
    private readonly record struct Arc(string Source, string Target, int Weight) : IEdge<string>;

    [Test]
    public async Task Bellman_ford_lists_the_edges_of_a_negative_cycle_in_order()
    {
        var bc = new Arc("B", "C", 1);
        var cd = new Arc("C", "D", 1);
        var db = new Arc("D", "B", -3);
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), bc, cd, db, new("D", "E", 1)]);

        var result = graph.BellmanFord("A", e => e.Weight);

        await Assert.That(result.HasNegativeCycle).IsTrue();
        await AssertRotationOf([bc, cd, db], result.NegativeCycle);
    }

    [Test]
    public async Task Negative_cycle_vertices_keep_their_meaning()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), new("B", "C", 1), new("C", "D", 1), new("D", "B", -3), new("D", "E", 1)]);

        var result = graph.BellmanFord("A", e => e.Weight);

        // Endpoints of the edges that can still be relaxed after |V| - 1 rounds, in edge order.
        await Assert.That(result.NegativeCycleVertices).IsEquivalentTo(["B", "C"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_negative_self_loop_is_a_cycle_of_one_edge()
    {
        var loop = new Arc("B", "B", -1);
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), loop]);

        var result = graph.BellmanFord("A", e => e.Weight);

        await Assert.That(result.NegativeCycle).IsEquivalentTo([loop], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Without_a_reachable_negative_cycle_the_witness_is_empty()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), new("B", "C", -1), new("X", "Y", -1), new("Y", "X", -1)]);

        var result = graph.BellmanFord("A", e => e.Weight);

        await Assert.That(result.HasNegativeCycle).IsFalse();
        await Assert.That(result.NegativeCycle).IsEmpty();
    }

    [Test]
    public async Task Bellman_ford_distances_do_not_change_when_the_cycle_is_extracted()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), new("B", "C", 1), new("C", "D", 1), new("D", "B", -3)]);

        var result = graph.BellmanFord("A", e => e.Weight);

        // Three rounds over four vertices: the values after the last relaxation round.
        await Assert.That(result.Distances).IsEquivalentTo(new Dictionary<string, int> { ["A"] = 0, ["B"] = -1, ["C"] = 1, ["D"] = 2 }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Floyd_warshall_lists_the_edges_of_a_negative_cycle_in_order()
    {
        var bc = new Arc("B", "C", 1);
        var cd = new Arc("C", "D", 1);
        var db = new Arc("D", "B", -3);
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), bc, cd, db]);

        var result = graph.FloydWarshall(e => e.Weight);

        await Assert.That(result.HasNegativeCycle).IsTrue();
        await AssertRotationOf([bc, cd, db], result.NegativeCycle);
    }

    [Test]
    public async Task All_pairs_results_without_a_negative_cycle_have_an_empty_witness()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 2), new("B", "C", -1)]);

        await Assert.That(graph.FloydWarshall(e => e.Weight).NegativeCycle).IsEmpty();
        await Assert.That(graph.Johnson(e => e.Weight).NegativeCycle).IsEmpty();
    }

    [Test]
    public void Johnson_still_rejects_a_negative_cycle()
    {
        var graph = Graph.CreateDirected<string, Arc>([new("A", "B", 1), new("B", "A", -2)]);

        Assert.ThrowsExactly<InvalidOperationException>(() => graph.Johnson(e => e.Weight));
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 200; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Every_reported_negative_cycle_is_closed_and_negative(int seed)
    {
        var graph = GraphShape.Create(seed, maxVertices: 12).ToDirected(VertexKinds.Int);
        int Weight(WEdge<int> edge) => edge.Weight - 2;

        foreach (var source in graph.Vertices)
        {
            var bellmanFord = graph.BellmanFord(source, Weight);
            await Assert.That(bellmanFord.NegativeCycle.Count > 0).IsEqualTo(bellmanFord.HasNegativeCycle);
            if (bellmanFord.HasNegativeCycle)
            {
                await AssertClosedNegativeCycle(bellmanFord.NegativeCycle, Weight);
                await Assert.That(bellmanFord.IsReachable(bellmanFord.NegativeCycle[0].Source)).IsTrue();
            }
        }

        var floydWarshall = graph.FloydWarshall(Weight);
        await Assert.That(floydWarshall.NegativeCycle.Count > 0).IsEqualTo(floydWarshall.HasNegativeCycle);
        if (floydWarshall.HasNegativeCycle)
        {
            await AssertClosedNegativeCycle(floydWarshall.NegativeCycle, Weight);
        }
    }

    [Test]
    public async Task Floating_point_weights_give_a_closed_negative_cycle()
    {
        var graph = Graph.CreateDirected<string>([("A", "B"), ("B", "C"), ("C", "A"), ("C", "D")]);
        double Weight(Edge<string> edge) => edge.Target == "A" ? -0.30000000000000004 : 0.1;

        var bellmanFord = graph.BellmanFord("A", Weight);
        var floydWarshall = graph.FloydWarshall(Weight);

        await AssertClosedNegativeCycle(bellmanFord.NegativeCycle, Weight);
        await AssertClosedNegativeCycle(floydWarshall.NegativeCycle, Weight);
    }

    private static async Task AssertClosedNegativeCycle<TVertex, TEdge, TCost>(IReadOnlyList<TEdge> cycle, Func<TEdge, TCost> weight)
        where TEdge : IEdge<TVertex>
        where TCost : System.Numerics.INumber<TCost>
    {
        await Assert.That(cycle).IsNotEmpty();
        var total = TCost.Zero;
        for (var i = 0; i < cycle.Count; i++)
        {
            await Assert.That(cycle[(i + 1) % cycle.Count].Source).IsEqualTo(cycle[i].Target);
            total += weight(cycle[i]);
        }

        await Assert.That(total < TCost.Zero).IsTrue().Because($"The cycle weighs {total}.");
    }

    private static async Task AssertClosedNegativeCycle(IReadOnlyList<WEdge<int>> cycle, Func<WEdge<int>, int> weight) =>
        await AssertClosedNegativeCycle<int, WEdge<int>, int>(cycle, weight);

    private static async Task AssertClosedNegativeCycle(IReadOnlyList<Edge<string>> cycle, Func<Edge<string>, double> weight) =>
        await AssertClosedNegativeCycle<string, Edge<string>, double>(cycle, weight);

    private static async Task AssertRotationOf<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        await Assert.That(actual.Count).IsEqualTo(expected.Count);
        var start = actual.ToList().IndexOf(expected[0]);
        await Assert.That(start >= 0).IsTrue().Because("The cycle does not contain the expected first edge.");
        await Assert.That([.. actual.Skip(start), .. actual.Take(start)]).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }
}
