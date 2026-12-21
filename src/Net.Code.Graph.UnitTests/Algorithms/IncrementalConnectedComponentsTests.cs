using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class IncrementalConnectedComponentsTests
{
    [Test]
    public async Task Edges_join_components_as_they_are_added()
    {
        var components = new IncrementalConnectedComponents<string>();
        components.AddVertex("a");
        components.AddVertex("b");
        components.AddVertex("c");
        await Assert.That(components.ComponentCount).IsEqualTo(3);

        await Assert.That(components.AddEdge("a", "b")).IsTrue();
        await Assert.That(components.AddEdge("b", "a")).IsFalse();
        await Assert.That(components.AreConnected("a", "b")).IsTrue();
        await Assert.That(components.AreConnected("a", "c")).IsFalse();
        await Assert.That(components.ComponentCount).IsEqualTo(2);

        await Assert.That(components.AddEdge(new Edge<string>("c", "d"))).IsTrue();
        await Assert.That(components.VertexCount).IsEqualTo(4);
        await Assert.That(components.ComponentCount).IsEqualTo(2);
        await Assert.That(components.GetComponentSize("d")).IsEqualTo(2);
        await Assert.That(components.AddEdge("d", "a")).IsTrue();
        await Assert.That(components.ComponentCount).IsEqualTo(1);
        await Assert.That(components.GetComponentSize("b")).IsEqualTo(4);
        await Assert.That(components.AreConnected("a", "a")).IsTrue();
    }

    [Test]
    public async Task Starts_from_a_graph_and_does_not_follow_it()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("c", "b")]);
        graph.AddVertex("d");

        var components = graph.IncrementalConnectedComponents();
        graph.AddEdge(("d", "a"));

        await Assert.That(components.ComponentCount).IsEqualTo(2);
        await Assert.That(components.AreConnected("a", "c")).IsTrue();
        await Assert.That(components.AreConnected("a", "d")).IsFalse();
        await Assert.That(Graph.CreateUndirected<int>([(1, 2), (3, 4)]).IncrementalConnectedComponents().ComponentCount).IsEqualTo(2);
    }

    [Test]
    public async Task Uses_the_vertex_comparer()
    {
        var graph = Graph.CreateUndirected<string>(StringComparer.OrdinalIgnoreCase);
        graph.AddEdge(("a", "B"));

        var components = graph.IncrementalConnectedComponents();

        await Assert.That(components.VertexComparer).IsSameReferenceAs(StringComparer.OrdinalIgnoreCase);
        await Assert.That(components.AreConnected("A", "b")).IsTrue();
        await Assert.That(components.ContainsVertex("A")).IsTrue();
        await Assert.That(components.AddVertex("b")).IsFalse();
    }

    [Test]
    public async Task Arguments_are_checked()
    {
        var components = new IncrementalConnectedComponents<string>();
        components.AddVertex("a");

        Assert.ThrowsExactly<ArgumentException>(() => components.AreConnected("a", "x"));
        Assert.ThrowsExactly<ArgumentException>(() => components.GetComponentSize("x"));
        Assert.ThrowsExactly<ArgumentNullException>(() => components.AddVertex(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => components.AddEdge("a", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).IncrementalConnectedComponents());
    }

    public static List<int> Seeds() => DifferentialTests.SeedData();

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Agrees_with_connected_components_after_every_edge(int seed)
    {
        await AssertAgrees(GraphShape.Create(seed), VertexKinds.Int);
        await AssertAgrees(GraphShape.Create(seed), VertexKinds.Struct);
        await AssertAgrees(GraphShape.Create(seed), VertexKinds.Class);
    }

    private static async Task AssertAgrees<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var full = ShapeGraphs.Undirected(shape, kind);
        var growing = Graph.CreateUndirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
        var components = new IncrementalConnectedComponents<TVertex>(kind.ExplicitComparer);
        foreach (var vertex in full.Vertices)
        {
            growing.AddVertex(vertex);
            components.AddVertex(vertex);
        }

        foreach (var edge in full.Edges)
        {
            growing.AddEdge(edge);
            var before = components.ComponentCount;
            var joined = components.AddEdge(edge);
            await Assert.That(components.ComponentCount == before - 1).IsEqualTo(joined);

            var expected = growing.ConnectedComponents();
            await Assert.That(components.ComponentCount).IsEqualTo(expected.ComponentCount);
            foreach (var vertex in growing.Vertices)
            {
                await Assert.That(components.AreConnected(vertex, edge.Source)).IsEqualTo(expected.GetComponentIndex(vertex) == expected.GetComponentIndex(edge.Source));
                await Assert.That(components.GetComponentSize(vertex)).IsEqualTo(expected.Components[expected.GetComponentIndex(vertex)].Count);
            }
        }
    }
}
