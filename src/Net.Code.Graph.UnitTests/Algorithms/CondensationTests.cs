using Net.Code.Graph.Algorithms.Condensation;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class CondensationTests
{
    private readonly record struct Link(string Source, string Target, int Id) : IEdge<string>;

    [Fact]
    public void Condensation_merges_each_strong_component_into_one_vertex()
    {
        var graph = Graph.CreateDirected<string, Link>(
        [
            new("a", "b", 1), new("b", "a", 2), new("b", "c", 3), new("c", "d", 4),
            new("d", "c", 5), new("a", "c", 6), new("d", "e", 7),
        ]);

        var result = graph.Condensation();

        Assert.Equal(3, result.ComponentCount);
        Assert.Equal(["a", "b"], result.Components[0].Order());
        Assert.Equal(["c", "d"], result.Components[1].Order());
        Assert.Equal(["e"], result.Components[2]);
        Assert.Equal([0, 1, 2], result.Graph.Vertices);
        var edges = result.Graph.Edges.ToArray();
        Assert.Equal(2, edges.Length);
        Assert.Equal((0, 1), (edges[0].Source, edges[0].Target));
        Assert.Equal([3, 6], edges[0].Edges.Select(edge => edge.Id));
        Assert.Equal((1, 2), (edges[1].Source, edges[1].Target));
        Assert.Equal([7], edges[1].Edges.Select(edge => edge.Id));
    }

    [Fact]
    public void Component_indexes_match_strongly_connected_components()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1), (3, 4), (5, 4), (4, 6), (6, 4)]);
        graph.AddVertex(7);

        var condensation = graph.Condensation();
        var components = graph.StronglyConnectedComponents();

        Assert.Equal(components.ComponentCount, condensation.ComponentCount);
        for (var i = 0; i < components.ComponentCount; i++)
        {
            Assert.Equal(components.Components[i], condensation.Components[i]);
        }

        foreach (var vertex in graph.Vertices)
        {
            Assert.Equal(components.GetComponentIndex(vertex), condensation.GetComponentIndex(vertex));
        }
    }

    [Fact]
    public void Condensed_graph_is_acyclic_with_edges_from_lower_to_higher_components()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3), (3, 4), (4, 3), (4, 1)]);

        var result = graph.Condensation();

        Assert.Equal(1, result.ComponentCount);
        Assert.Empty(result.Graph.Edges);
        Assert.False(result.Graph.TopologicalSort().HasCycle);
    }

    [Fact]
    public void Self_loops_and_edges_inside_a_component_are_not_condensed_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "a"), ("a", "b"), ("b", "b")]);

        var result = graph.Condensation();

        Assert.Equal(2, result.ComponentCount);
        var edge = Assert.Single(result.Graph.Edges);
        Assert.Equal((0, 1), (edge.Source, edge.Target));
        Assert.Equal(("a", "b"), (edge.Edges.Single().Source, edge.Edges.Single().Target));
    }

    [Fact]
    public void Empty_graph_condenses_to_an_empty_graph()
    {
        var result = Graph.CreateDirected<int>().Condensation();

        Assert.Equal(0, result.ComponentCount);
        Assert.Empty(result.Components);
        Assert.Equal(0, result.Graph.VertexCount);
    }

    [Fact]
    public void Lookup_of_an_unknown_vertex()
    {
        var result = Graph.CreateDirected<string>([("a", "b")]).Condensation();

        Assert.False(result.TryGetComponentIndex("x", out var index));
        Assert.Equal(-1, index);
        Assert.Throws<KeyNotFoundException>(() => result.GetComponentIndex("x"));
        Assert.Throws<ArgumentNullException>(() => result.GetComponentIndex(null!));
    }

    [Fact]
    public void Null_graph_throws()
    {
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).Condensation());
    }

    [Fact]
    public void Results_cannot_be_mutated_through_a_cast()
    {
        var result = Graph.CreateDirected<string>([("a", "b"), ("b", "a"), ("b", "c"), ("a", "c")]).Condensation();

        ReadOnlyAssert.Collection(result.Components);
        ReadOnlyAssert.Collection(result.Components[0]);
        ReadOnlyAssert.Collection(result.Graph.Edges.Single().Edges);
    }

    [Fact]
    public void Works_with_class_vertices_and_a_comparer()
    {
        var graph = Graph.CreateDirected<Node>(NodeNameComparer.Instance);
        graph.AddEdge((new Node("a"), new Node("B")));
        graph.AddEdge((new Node("b"), new Node("A")));
        graph.AddEdge((new Node("A"), new Node("c")));

        var result = graph.Condensation();

        Assert.Equal(2, result.ComponentCount);
        Assert.Equal(result.GetComponentIndex(new Node("A")), result.GetComponentIndex(new Node("b")));
    }

    [Fact]
    public void Facade_exposes_condensation()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3)]);

        Assert.Equal(2, graph.Algorithms().Structure().Condensation().ComponentCount);
    }

    public static TheoryData<int> Seeds() => DifferentialTests.SeedData();

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Agrees_with_mutual_reachability(int seed)
    {
        AssertAgreesWithOracle(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Int));
        AssertAgreesWithOracle(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.String));
        AssertAgreesWithOracle(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Struct));
        AssertAgreesWithOracle(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Class));
    }

    private static void AssertAgreesWithOracle<TVertex>(DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph)
        where TVertex : notnull
    {
        var vertices = graph.Vertices.ToList();
        var reach = ShapeGraphs.Reachability(graph);
        var result = graph.Condensation();

        for (var u = 0; u < vertices.Count; u++)
        {
            for (var v = 0; v < vertices.Count; v++)
            {
                var together = u == v || (reach[u, v] && reach[v, u]);
                Assert.Equal(together, result.GetComponentIndex(vertices[u]) == result.GetComponentIndex(vertices[v]));
            }
        }

        Assert.Equal(vertices.Count, result.Components.Sum(component => component.Count));
        var expected = graph.Edges
            .Select(edge => (Source: result.GetComponentIndex(edge.Source), Target: result.GetComponentIndex(edge.Target), Edge: edge))
            .Where(item => item.Source != item.Target)
            .GroupBy(item => (item.Source, item.Target))
            .ToDictionary(group => group.Key, group => group.Select(item => item.Edge).ToArray());
        var actual = result.Graph.Edges.ToArray();
        Assert.Equal(expected.Count, actual.Length);
        foreach (var edge in actual)
        {
            Assert.True(edge.Source < edge.Target);
            Assert.Equal(expected[(edge.Source, edge.Target)], edge.Edges);
        }
    }
}
