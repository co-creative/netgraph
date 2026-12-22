using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class RandomWalkRuleTests
{
    private static readonly (string, string)[] Square = [("a", "b"), ("b", "c"), ("c", "d"), ("d", "a"), ("a", "c")];

    [Test]
    public async Task With_factor_zero_no_edge_is_taken_twice()
    {
        var graph = Graph.CreateUndirected<string>([.. Square]);

        for (var seed = 0; seed < 50; seed++)
        {
            var walk = graph.VanishingRandomWalk("a", 100, factor: 0, seed: seed);

            await Assert.That(walk.Edges.Distinct().Count()).IsEqualTo(walk.StepCount);
            var left = graph.Edges.Except(walk.Edges).Where(edge => edge.Source == walk.End || edge.Target == walk.End);
            await Assert.That(left).IsEmpty();
        }
    }

    [Test]
    public async Task With_factor_one_the_choices_stay_uniform_and_a_small_factor_spreads_them()
    {
        // Two self-loops: count how often the first two steps take the same one.
        var graph = Graph.CreateDirected<string, WEdge<string>>([new("a", "a", 1, 1), new("a", "a", 1, 2)]);
        int Repeats(double factor) => Enumerable.Range(0, 4000).Count(seed =>
            graph.VanishingRandomWalk("a", 2, factor, seed: seed).Edges is var edges && edges[0].Id == edges[1].Id);

        await Assert.That(Repeats(1) / 4000d).IsBetween(0.46, 0.54);
        await Assert.That(Repeats(0.25) / 4000d).IsBetween(0.17, 0.23); // 0.25 / 1.25
    }

    [Test]
    public async Task Vanishing_walks_use_the_weights_leave_them_alone_and_repeat_with_a_seed()
    {
        var graph = Graph.CreateDirected<string>([.. Square]);
        double Weight(Edge<string> edge) => edge.Target == "c" && edge.Source == "a" ? 0 : 2;

        var walk = graph.VanishingRandomWalk("a", 30, 0.5, Weight, seed: 5);

        await Assert.That(string.Concat(walk.Vertices.Take(6))).IsEqualTo("abcdab");
        await Assert.That(graph.VanishingRandomWalk("a", 30, 0.5, Weight, seed: 5).Vertices).IsEquivalentTo(walk.Vertices, CollectionOrdering.Matching);
        await Assert.That(walk.StepCount).IsEqualTo(30);
    }

    [Test]
    public async Task Round_robin_takes_the_edges_of_a_vertex_in_turn()
    {
        var directed = Graph.CreateDirected<string>([("a", "b"), ("a", "c"), ("b", "a"), ("c", "a")]);
        var undirected = Graph.CreateUndirected<string>([("a", "b"), ("a", "c")]);

        await Assert.That(string.Concat(directed.RoundRobinWalk("a", 6).Vertices)).IsEqualTo("abacaba");
        await Assert.That(string.Concat(undirected.RoundRobinWalk("a", 6).Vertices)).IsEqualTo("abacaba");
    }

    [Test]
    public async Task Walks_stop_at_a_dead_end_and_reject_bad_arguments()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        await Assert.That(graph.RoundRobinWalk("a", 9).End).IsEqualTo("b");
        await Assert.That(graph.VanishingRandomWalk("a", 9, 0.5).End).IsEqualTo("b");
        await Assert.That(graph.RoundRobinWalk("a", 0).StepCount).IsEqualTo(0);
        await Assert.That(() => graph.RoundRobinWalk("x", 1)).Throws<ArgumentException>();
        await Assert.That(() => graph.RoundRobinWalk("a", -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => graph.VanishingRandomWalk("a", 1, 1.1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => graph.VanishingRandomWalk("a", 1, double.NaN)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => graph.VanishingRandomWalk("a", 1, 1, _ => -1)).Throws<ArgumentOutOfRangeException>();
    }
}
