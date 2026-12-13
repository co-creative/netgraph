using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class RandomWalkTests
{
    private sealed record Link(string Source, string Target, double Weight) : IEdge<string>;

    [Fact]
    public void Same_seed_gives_the_same_walk()
    {
        var graph = GraphGenerators.Complete(8);

        var first = graph.RandomWalk(0, 50, seed: 3);
        var second = graph.RandomWalk(0, 50, seed: 3);

        Assert.Equal(first.Vertices, second.Vertices);
        Assert.Equal(first.Edges, second.Edges);
        Assert.Equal(50, first.StepCount);
        Assert.Equal(51, first.Vertices.Count);
    }

    [Fact]
    public void Walk_follows_edges_on_directed_and_undirected_graphs()
    {
        var directed = GraphGenerators.RandomDirected(20, 0.3, seed: 1);
        var undirected = GraphGenerators.ErdosRenyi(20, 0.3, seed: 1);

        var d = directed.RandomWalk(0, 200, seed: 5);
        var u = undirected.RandomWalk(0, 200, seed: 5);

        for (var i = 0; i < d.StepCount; i++)
        {
            Assert.Equal((d.Vertices[i], d.Vertices[i + 1]), (d.Edges[i].Source, d.Edges[i].Target));
        }

        for (var i = 0; i < u.StepCount; i++)
        {
            var edge = u.Edges[i];
            Assert.True((edge.Source, edge.Target) == (u.Vertices[i], u.Vertices[i + 1]) || (edge.Target, edge.Source) == (u.Vertices[i], u.Vertices[i + 1]));
        }
    }

    [Fact]
    public void Walk_stops_at_a_vertex_without_outgoing_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);

        var walk = graph.RandomWalk("a", 10, seed: 1);

        Assert.Equal(["a", "b", "c"], walk.Vertices);
        Assert.Equal("c", walk.End);
    }

    [Fact]
    public void Zero_steps_stay_at_the_start()
    {
        var walk = Graph.CreateUndirected<int>([(1, 2)]).RandomWalk(1, 0);

        Assert.Equal([1], walk.Vertices);
        Assert.Empty(walk.Edges);
    }

    [Fact]
    public void Weighted_steps_are_proportional_to_the_weights()
    {
        var graph = Graph.CreateDirected<string, Link>(
            [new("hub", "zero", 0), new("hub", "one", 1), new("hub", "three", 3), new("one", "hub", 1), new("three", "hub", 1), new("zero", "hub", 1)]);

        var walk = graph.RandomWalk("hub", 40_000, link => link.Weight, seed: 11);

        var counts = walk.Vertices.CountBy(vertex => vertex).ToDictionary();
        Assert.False(counts.ContainsKey("zero"));
        Assert.InRange((double)counts["three"] / counts["one"], 2.8, 3.2);
    }

    [Fact]
    public void Weighted_walk_stops_where_every_weight_is_zero()
    {
        var graph = Graph.CreateUndirected<string, Link>([new("a", "b", 1), new("b", "c", 0)]);

        var walk = graph.RandomWalk("c", 5, link => link.Weight, seed: 2);

        Assert.Equal(["c"], walk.Vertices);
    }

    [Fact]
    public void Arguments_are_checked()
    {
        var graph = Graph.CreateDirected<string, Link>([new("a", "b", 1), new("b", "a", -1)]);

        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<string, Link>)null!).RandomWalk("a", 1));
        Assert.Throws<ArgumentException>(() => graph.RandomWalk("x", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.RandomWalk("a", -1));
        Assert.Throws<ArgumentNullException>(() => graph.RandomWalk("a", 1, (Func<Link, double>)null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.RandomWalk("a", 1, link => link.Weight));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.RandomWalk("a", 1, _ => double.NaN));
    }

    [Fact]
    public void Results_facade_and_class_vertices()
    {
        var graph = Graph.CreateDirected<Node>(NodeNameComparer.Instance);
        graph.AddEdge((new Node("a"), new Node("B")));
        graph.AddEdge((new Node("b"), new Node("A")));

        var walk = graph.RandomWalk(new Node("A"), 4, seed: 1);
        Assert.Equal(5, walk.Vertices.Count);
        ReadOnlyAssert.Collection(walk.Vertices);
        ReadOnlyAssert.Collection(walk.Edges);
        Assert.Equal(4, graph.Algorithms().Traversal().RandomWalk(new Node("a"), 4, seed: 1).StepCount);
        Assert.Equal(4, graph.Algorithms().Traversal().RandomWalk(new Node("a"), 4, _ => 1d, seed: 1).StepCount);
    }

    [Fact]
    public void Uniform_steps_count_parallel_edges()
    {
        var graph = Graph.CreateDirected<string>([("hub", "a"), ("hub", "b"), ("hub", "b"), ("a", "hub"), ("b", "hub")]);

        var walk = graph.RandomWalk("hub", 60_000, seed: 7);

        var counts = walk.Vertices.CountBy(vertex => vertex).ToDictionary();
        Assert.InRange((double)counts["b"] / counts["a"], 1.9, 2.1);
    }
}
