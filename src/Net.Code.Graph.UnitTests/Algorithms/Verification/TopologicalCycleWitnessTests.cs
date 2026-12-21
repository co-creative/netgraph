using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class TopologicalCycleWitnessTests
{
    [Test]
    public async Task Cycle_lists_the_vertices_of_one_directed_cycle_in_order()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var result = graph.TopologicalSort();

        await Assert.That(result.HasCycle).IsTrue();
        await AssertRotationOf(["a", "b", "c"], result.Cycle);
    }

    [Test]
    public async Task Cycle_vertices_keep_their_meaning()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var result = graph.TopologicalSort();

        // Every vertex on or behind a cycle, in insertion order.
        await Assert.That(result.CycleVertices).IsEquivalentTo(["a", "b", "c", "d"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_self_loop_is_a_cycle_of_one_vertex()
    {
        var graph = Graph.CreateDirected<string>([("x", "a"), ("a", "a"), ("a", "b")]);

        var result = graph.TopologicalSort();

        await Assert.That(result.Cycle).IsEquivalentTo(["a"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task An_acyclic_graph_has_an_empty_cycle()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

        var result = graph.TopologicalSort();

        await Assert.That(result.HasCycle).IsFalse();
        await Assert.That(result.Cycle).IsEmpty();
    }

    [Test]
    public async Task The_cycle_is_found_behind_vertices_that_only_depend_on_it()
    {
        // d and e are left over because they depend on the cycle; the walk must still land on b -> c -> b.
        var graph = Graph.CreateDirected<string>([("d", "e"), ("c", "d"), ("a", "b"), ("b", "c"), ("c", "b")]);

        var result = graph.TopologicalSort();

        await AssertRotationOf(["b", "c"], result.Cycle);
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
    public async Task Every_reported_cycle_is_a_closed_directed_walk_of_distinct_vertices(int seed)
    {
        var graph = GraphShape.Create(seed).ToDirected(VertexKinds.String);

        var result = graph.TopologicalSort();

        await Assert.That(result.Cycle.Count > 0).IsEqualTo(result.HasCycle);
        await Assert.That(result.Cycle.Distinct().Count()).IsEqualTo(result.Cycle.Count);
        for (var i = 0; i < result.Cycle.Count; i++)
        {
            var from = result.Cycle[i];
            var to = result.Cycle[(i + 1) % result.Cycle.Count];
            await Assert.That(graph.OutEdges(from)).Contains(edge => edge.Target == to);
        }
    }

    private static async Task AssertRotationOf<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        await Assert.That(actual.Count).IsEqualTo(expected.Count);
        var start = actual.ToList().IndexOf(expected[0]);
        await Assert.That(start >= 0).IsTrue().Because("The cycle does not contain the expected first vertex.");
        await Assert.That([.. actual.Skip(start), .. actual.Take(start)]).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }
}
