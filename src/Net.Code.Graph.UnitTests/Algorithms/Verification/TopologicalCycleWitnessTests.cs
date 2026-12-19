using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class TopologicalCycleWitnessTests
{
    [Fact]
    public void Cycle_lists_the_vertices_of_one_directed_cycle_in_order()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var result = graph.TopologicalSort();

        Assert.True(result.HasCycle);
        AssertRotationOf(["a", "b", "c"], result.Cycle);
    }

    [Fact]
    public void Cycle_vertices_keep_their_meaning()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var result = graph.TopologicalSort();

        // Every vertex on or behind a cycle, in insertion order.
        Assert.Equal(["a", "b", "c", "d"], result.CycleVertices);
    }

    [Fact]
    public void A_self_loop_is_a_cycle_of_one_vertex()
    {
        var graph = Graph.CreateDirected<string>([("x", "a"), ("a", "a"), ("a", "b")]);

        var result = graph.TopologicalSort();

        Assert.Equal(["a"], result.Cycle);
    }

    [Fact]
    public void An_acyclic_graph_has_an_empty_cycle()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

        var result = graph.TopologicalSort();

        Assert.False(result.HasCycle);
        Assert.Empty(result.Cycle);
    }

    [Fact]
    public void The_cycle_is_found_behind_vertices_that_only_depend_on_it()
    {
        // d and e are left over because they depend on the cycle; the walk must still land on b -> c -> b.
        var graph = Graph.CreateDirected<string>([("d", "e"), ("c", "d"), ("a", "b"), ("b", "c"), ("c", "b")]);

        var result = graph.TopologicalSort();

        AssertRotationOf(["b", "c"], result.Cycle);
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
    public void Every_reported_cycle_is_a_closed_directed_walk_of_distinct_vertices(int seed)
    {
        var graph = GraphShape.Create(seed).ToDirected(VertexKinds.String);

        var result = graph.TopologicalSort();

        Assert.Equal(result.HasCycle, result.Cycle.Count > 0);
        Assert.Equal(result.Cycle.Count, result.Cycle.Distinct().Count());
        for (var i = 0; i < result.Cycle.Count; i++)
        {
            var from = result.Cycle[i];
            var to = result.Cycle[(i + 1) % result.Cycle.Count];
            Assert.Contains(graph.OutEdges(from), edge => edge.Target == to);
        }
    }

    private static void AssertRotationOf<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        var start = actual.ToList().IndexOf(expected[0]);
        Assert.True(start >= 0, "The cycle does not contain the expected first vertex.");
        Assert.Equal(expected, [.. actual.Skip(start), .. actual.Take(start)]);
    }
}
