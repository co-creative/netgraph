using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class RandomWalkTests
{
    private sealed record Link(string Source, string Target, double Weight) : IEdge<string>;

    [Test]
    public async Task Same_seed_gives_the_same_walk()
    {
        var graph = GraphGenerators.Complete(8);

        var first = graph.RandomWalk(0, 50, seed: 3);
        var second = graph.RandomWalk(0, 50, seed: 3);

        await Assert.That(second.Vertices).IsEquivalentTo(first.Vertices, CollectionOrdering.Matching);
        await Assert.That(second.Edges).IsEquivalentTo(first.Edges, CollectionOrdering.Matching);
        await Assert.That(first.StepCount).IsEqualTo(50);
        await Assert.That(first.Vertices.Count).IsEqualTo(51);
    }

    [Test]
    public async Task Walk_follows_edges_on_directed_and_undirected_graphs()
    {
        var directed = GraphGenerators.RandomDirected(20, 0.3, seed: 1);
        var undirected = GraphGenerators.ErdosRenyi(20, 0.3, seed: 1);

        var d = directed.RandomWalk(0, 200, seed: 5);
        var u = undirected.RandomWalk(0, 200, seed: 5);

        for (var i = 0; i < d.StepCount; i++)
        {
            await Assert.That((d.Edges[i].Source, d.Edges[i].Target)).IsEqualTo((d.Vertices[i], d.Vertices[i + 1]));
        }

        for (var i = 0; i < u.StepCount; i++)
        {
            var edge = u.Edges[i];
            await Assert.That((edge.Source, edge.Target) == (u.Vertices[i], u.Vertices[i + 1]) || (edge.Target, edge.Source) == (u.Vertices[i], u.Vertices[i + 1])).IsTrue();
        }
    }

    [Test]
    public async Task Walk_stops_at_a_vertex_without_outgoing_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);

        var walk = graph.RandomWalk("a", 10, seed: 1);

        await Assert.That(walk.Vertices).IsEquivalentTo(["a", "b", "c"], CollectionOrdering.Matching);
        await Assert.That(walk.End).IsEqualTo("c");
    }

    [Test]
    public async Task Zero_steps_stay_at_the_start()
    {
        var walk = Graph.CreateUndirected<int>([(1, 2)]).RandomWalk(1, 0);

        await Assert.That(walk.Vertices).IsEquivalentTo([1], CollectionOrdering.Matching);
        await Assert.That(walk.Edges).IsEmpty();
    }

    [Test]
    public async Task Weighted_steps_are_proportional_to_the_weights()
    {
        var graph = Graph.CreateDirected<string, Link>(
            [new("hub", "zero", 0), new("hub", "one", 1), new("hub", "three", 3), new("one", "hub", 1), new("three", "hub", 1), new("zero", "hub", 1)]);

        var walk = graph.RandomWalk("hub", 40_000, link => link.Weight, seed: 11);

        var counts = walk.Vertices.CountBy(vertex => vertex).ToDictionary();
        await Assert.That(counts.ContainsKey("zero")).IsFalse();
        await Assert.That((double)counts["three"] / counts["one"]).IsBetween(2.8, 3.2).Inclusive();
    }

    [Test]
    public async Task Weighted_walk_stops_where_every_weight_is_zero()
    {
        var graph = Graph.CreateUndirected<string, Link>([new("a", "b", 1), new("b", "c", 0)]);

        var walk = graph.RandomWalk("c", 5, link => link.Weight, seed: 2);

        await Assert.That(walk.Vertices).IsEquivalentTo(["c"], CollectionOrdering.Matching);
    }

    [Test]
    public void Arguments_are_checked()
    {
        var graph = Graph.CreateDirected<string, Link>([new("a", "b", 1), new("b", "a", -1)]);

        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<string, Link>)null!).RandomWalk("a", 1));
        Assert.ThrowsExactly<ArgumentException>(() => graph.RandomWalk("x", 1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.RandomWalk("a", -1));
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.RandomWalk("a", 1, (Func<Link, double>)null!));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.RandomWalk("a", 1, link => link.Weight));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.RandomWalk("a", 1, _ => double.NaN));
    }

    [Test]
    public async Task Results_facade_and_class_vertices()
    {
        var graph = Graph.CreateDirected<Node>(NodeNameComparer.Instance);
        graph.AddEdge((new Node("a"), new Node("B")));
        graph.AddEdge((new Node("b"), new Node("A")));

        var walk = graph.RandomWalk(new Node("A"), 4, seed: 1);
        await Assert.That(walk.Vertices.Count).IsEqualTo(5);
        await ReadOnlyAssert.Collection(walk.Vertices);
        await ReadOnlyAssert.Collection(walk.Edges);
        await Assert.That(graph.Algorithms().Traversal().RandomWalk(new Node("a"), 4, seed: 1).StepCount).IsEqualTo(4);
        await Assert.That(graph.Algorithms().Traversal().RandomWalk(new Node("a"), 4, _ => 1d, seed: 1).StepCount).IsEqualTo(4);
    }

    [Test]
    public async Task Uniform_steps_count_parallel_edges()
    {
        var graph = Graph.CreateDirected<string>([("hub", "a"), ("hub", "b"), ("hub", "b"), ("a", "hub"), ("b", "hub")]);

        var walk = graph.RandomWalk("hub", 60_000, seed: 7);

        var counts = walk.Vertices.CountBy(vertex => vertex).ToDictionary();
        await Assert.That((double)counts["b"] / counts["a"]).IsBetween(1.9, 2.1).Inclusive();
    }
}
