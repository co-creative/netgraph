using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class IncrementalConnectedComponentsTests
{
    [Fact]
    public void Edges_join_components_as_they_are_added()
    {
        var components = new IncrementalConnectedComponents<string>();
        components.AddVertex("a");
        components.AddVertex("b");
        components.AddVertex("c");
        Assert.Equal(3, components.ComponentCount);

        Assert.True(components.AddEdge("a", "b"));
        Assert.False(components.AddEdge("b", "a"));
        Assert.True(components.AreConnected("a", "b"));
        Assert.False(components.AreConnected("a", "c"));
        Assert.Equal(2, components.ComponentCount);

        Assert.True(components.AddEdge(new Edge<string>("c", "d")));
        Assert.Equal(4, components.VertexCount);
        Assert.Equal(2, components.ComponentCount);
        Assert.Equal(2, components.GetComponentSize("d"));
        Assert.True(components.AddEdge("d", "a"));
        Assert.Equal(1, components.ComponentCount);
        Assert.Equal(4, components.GetComponentSize("b"));
        Assert.True(components.AreConnected("a", "a"));
    }

    [Fact]
    public void Starts_from_a_graph_and_does_not_follow_it()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("c", "b")]);
        graph.AddVertex("d");

        var components = graph.IncrementalConnectedComponents();
        graph.AddEdge(("d", "a"));

        Assert.Equal(2, components.ComponentCount);
        Assert.True(components.AreConnected("a", "c"));
        Assert.False(components.AreConnected("a", "d"));
        Assert.Equal(2, Graph.CreateUndirected<int>([(1, 2), (3, 4)]).IncrementalConnectedComponents().ComponentCount);
    }

    [Fact]
    public void Uses_the_vertex_comparer()
    {
        var graph = Graph.CreateUndirected<string>(StringComparer.OrdinalIgnoreCase);
        graph.AddEdge(("a", "B"));

        var components = graph.IncrementalConnectedComponents();

        Assert.Same(StringComparer.OrdinalIgnoreCase, components.VertexComparer);
        Assert.True(components.AreConnected("A", "b"));
        Assert.True(components.ContainsVertex("A"));
        Assert.False(components.AddVertex("b"));
    }

    [Fact]
    public void Arguments_are_checked()
    {
        var components = new IncrementalConnectedComponents<string>();
        components.AddVertex("a");

        Assert.Throws<ArgumentException>(() => components.AreConnected("a", "x"));
        Assert.Throws<ArgumentException>(() => components.GetComponentSize("x"));
        Assert.Throws<ArgumentNullException>(() => components.AddVertex(null!));
        Assert.Throws<ArgumentNullException>(() => components.AddEdge("a", null!));
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).IncrementalConnectedComponents());
    }

    public static TheoryData<int> Seeds() => DifferentialTests.SeedData();

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Agrees_with_connected_components_after_every_edge(int seed)
    {
        AssertAgrees(GraphShape.Create(seed), VertexKinds.Int);
        AssertAgrees(GraphShape.Create(seed), VertexKinds.Struct);
        AssertAgrees(GraphShape.Create(seed), VertexKinds.Class);
    }

    private static void AssertAgrees<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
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
            Assert.Equal(joined, components.ComponentCount == before - 1);

            var expected = growing.ConnectedComponents();
            Assert.Equal(expected.ComponentCount, components.ComponentCount);
            foreach (var vertex in growing.Vertices)
            {
                Assert.Equal(
                    expected.GetComponentIndex(vertex) == expected.GetComponentIndex(edge.Source),
                    components.AreConnected(vertex, edge.Source));
                Assert.Equal(expected.Components[expected.GetComponentIndex(vertex)].Count, components.GetComponentSize(vertex));
            }
        }
    }
}
