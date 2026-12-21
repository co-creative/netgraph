using Net.Code.Graph.Algorithms.Condensation;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class CondensationTests
{
    private readonly record struct Link(string Source, string Target, int Id) : IEdge<string>;

    [Test]
    public async Task Condensation_merges_each_strong_component_into_one_vertex()
    {
        var graph = Graph.CreateDirected<string, Link>(
        [
            new("a", "b", 1), new("b", "a", 2), new("b", "c", 3), new("c", "d", 4),
            new("d", "c", 5), new("a", "c", 6), new("d", "e", 7),
        ]);

        var result = graph.Condensation();

        await Assert.That(result.ComponentCount).IsEqualTo(3);
        await Assert.That(result.Components[0].Order()).IsEquivalentTo(["a", "b"], CollectionOrdering.Matching);
        await Assert.That(result.Components[1].Order()).IsEquivalentTo(["c", "d"], CollectionOrdering.Matching);
        await Assert.That(result.Components[2]).IsEquivalentTo(["e"], CollectionOrdering.Matching);
        await Assert.That(result.Graph.Vertices).IsEquivalentTo([0, 1, 2], CollectionOrdering.Matching);
        var edges = result.Graph.Edges.ToArray();
        await Assert.That(edges.Length).IsEqualTo(2);
        await Assert.That((edges[0].Source, edges[0].Target)).IsEqualTo((0, 1));
        await Assert.That(edges[0].Edges.Select(edge => edge.Id)).IsEquivalentTo([3, 6], CollectionOrdering.Matching);
        await Assert.That((edges[1].Source, edges[1].Target)).IsEqualTo((1, 2));
        await Assert.That(edges[1].Edges.Select(edge => edge.Id)).IsEquivalentTo([7], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Component_indexes_match_strongly_connected_components()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1), (3, 4), (5, 4), (4, 6), (6, 4)]);
        graph.AddVertex(7);

        var condensation = graph.Condensation();
        var components = graph.StronglyConnectedComponents();

        await Assert.That(condensation.ComponentCount).IsEqualTo(components.ComponentCount);
        for (var i = 0; i < components.ComponentCount; i++)
        {
            await Assert.That(condensation.Components[i]).IsEquivalentTo(components.Components[i], CollectionOrdering.Matching);
        }

        foreach (var vertex in graph.Vertices)
        {
            await Assert.That(condensation.GetComponentIndex(vertex)).IsEqualTo(components.GetComponentIndex(vertex));
        }
    }

    [Test]
    public async Task Condensed_graph_is_acyclic_with_edges_from_lower_to_higher_components()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3), (3, 4), (4, 3), (4, 1)]);

        var result = graph.Condensation();

        await Assert.That(result.ComponentCount).IsEqualTo(1);
        await Assert.That(result.Graph.Edges).IsEmpty();
        await Assert.That(result.Graph.TopologicalSort().HasCycle).IsFalse();
    }

    [Test]
    public async Task Self_loops_and_edges_inside_a_component_are_not_condensed_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "a"), ("a", "b"), ("b", "b")]);

        var result = graph.Condensation();

        await Assert.That(result.ComponentCount).IsEqualTo(2);
        var edge = await Assert.That(result.Graph.Edges).HasSingleItem();
        await Assert.That((edge.Source, edge.Target)).IsEqualTo((0, 1));
        await Assert.That((edge.Edges.Single().Source, edge.Edges.Single().Target)).IsEqualTo(("a", "b"));
    }

    [Test]
    public async Task Empty_graph_condenses_to_an_empty_graph()
    {
        var result = Graph.CreateDirected<int>().Condensation();

        await Assert.That(result.ComponentCount).IsEqualTo(0);
        await Assert.That(result.Components).IsEmpty();
        await Assert.That(result.Graph.VertexCount).IsEqualTo(0);
    }

    [Test]
    public async Task Lookup_of_an_unknown_vertex()
    {
        var result = Graph.CreateDirected<string>([("a", "b")]).Condensation();

        await Assert.That(result.TryGetComponentIndex("x", out var index)).IsFalse();
        await Assert.That(index).IsEqualTo(-1);
        Assert.ThrowsExactly<KeyNotFoundException>(() => result.GetComponentIndex("x"));
        Assert.ThrowsExactly<ArgumentNullException>(() => result.GetComponentIndex(null!));
    }

    [Test]
    public async Task Null_graph_throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).Condensation());
    }

    [Test]
    public async Task Results_cannot_be_mutated_through_a_cast()
    {
        var result = Graph.CreateDirected<string>([("a", "b"), ("b", "a"), ("b", "c"), ("a", "c")]).Condensation();

        await ReadOnlyAssert.Collection(result.Components);
        await ReadOnlyAssert.Collection(result.Components[0]);
        await ReadOnlyAssert.Collection(result.Graph.Edges.Single().Edges);
    }

    [Test]
    public async Task Works_with_class_vertices_and_a_comparer()
    {
        var graph = Graph.CreateDirected<Node>(NodeNameComparer.Instance);
        graph.AddEdge((new Node("a"), new Node("B")));
        graph.AddEdge((new Node("b"), new Node("A")));
        graph.AddEdge((new Node("A"), new Node("c")));

        var result = graph.Condensation();

        await Assert.That(result.ComponentCount).IsEqualTo(2);
        await Assert.That(result.GetComponentIndex(new Node("b"))).IsEqualTo(result.GetComponentIndex(new Node("A")));
    }

    [Test]
    public async Task Facade_exposes_condensation()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3)]);

        await Assert.That(graph.Algorithms().Structure().Condensation().ComponentCount).IsEqualTo(2);
    }

    public static List<int> Seeds() => DifferentialTests.SeedData();

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Agrees_with_mutual_reachability(int seed)
    {
        await AssertAgreesWithOracle(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Int));
        await AssertAgreesWithOracle(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.String));
        await AssertAgreesWithOracle(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Struct));
        await AssertAgreesWithOracle(ShapeGraphs.Directed(GraphShape.Create(seed), VertexKinds.Class));
    }

    private static async Task AssertAgreesWithOracle<TVertex>(DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph)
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
                await Assert.That(result.GetComponentIndex(vertices[u]) == result.GetComponentIndex(vertices[v])).IsEqualTo(together);
            }
        }

        await Assert.That(result.Components.Sum(component => component.Count)).IsEqualTo(vertices.Count);
        var expected = graph.Edges
            .Select(edge => (Source: result.GetComponentIndex(edge.Source), Target: result.GetComponentIndex(edge.Target), Edge: edge))
            .Where(item => item.Source != item.Target)
            .GroupBy(item => (item.Source, item.Target))
            .ToDictionary(group => group.Key, group => group.Select(item => item.Edge).ToArray());
        var actual = result.Graph.Edges.ToArray();
        await Assert.That(actual.Length).IsEqualTo(expected.Count);
        foreach (var edge in actual)
        {
            await Assert.That(edge.Source < edge.Target).IsTrue();
            await Assert.That(edge.Edges).IsEquivalentTo(expected[(edge.Source, edge.Target)], CollectionOrdering.Matching);
        }
    }
}
