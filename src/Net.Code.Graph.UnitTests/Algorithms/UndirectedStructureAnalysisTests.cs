using Net.Code.Graph.Algorithms.Structure;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class UndirectedStructureAnalysisTests
{
    private readonly record struct VertexId(int Value);

    private readonly record struct StructEdge(VertexId Source, VertexId Target) : IEdge<VertexId>;

    private sealed record VertexNode(string Id);

    private sealed class NodeEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Test]
    public async Task Articulation_points_and_bridges_return_expected_values_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);
        var v5 = new VertexId(5);
        var v6 = new VertexId(6);

        var e1 = new StructEdge(v1, v2);
        var e2 = new StructEdge(v2, v3);
        var e3 = new StructEdge(v3, v4);
        var e4 = new StructEdge(v3, v5);
        var e5 = new StructEdge(v5, v6);

        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            e1,
            e2,
            e3,
            e4,
            e5
        ]);

        var structure = graph.Algorithms().Structure();

        await Assert.That(structure.ArticulationPoints()).IsEquivalentTo([v2, v3, v5], CollectionOrdering.Matching);
        await Assert.That(structure.Bridges()).IsEquivalentTo([e1, e2, e3, e4, e5], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Articulation_points_and_bridges_support_class_vertices_and_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(a, b),
            new(b, c),
            new(c, a),
            new(c, d)
        ]);

        var structure = graph.Algorithms().Structure();
        var articulationPoints = structure.ArticulationPoints();
        var bridges = structure.Bridges();

        await Assert.That(articulationPoints.Select(vertex => vertex.Id).ToArray()).IsEquivalentTo(["C"], CollectionOrdering.Matching);
        await Assert.That(bridges.Select(edge => $"{edge.Source.Id}-{edge.Target.Id}").ToArray()).IsEquivalentTo(["C-D"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Eulerian_traversal_detects_and_constructs_circuit_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);

        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(v1, v2),
            new(v2, v3),
            new(v3, v1)
        ]);

        var result = graph.Algorithms().Structure().EulerianTraversal();

        await Assert.That(result.HasEulerianPath).IsTrue();
        await Assert.That(result.HasEulerianCircuit).IsTrue();
        await Assert.That(result.EdgePath.Count).IsEqualTo(3);
        await Assert.That(result.VertexPath.Count).IsEqualTo(4);
        await Assert.That(result.VertexPath[^1]).IsEqualTo(result.VertexPath[0]);
    }

    [Test]
    public async Task Eulerian_traversal_detects_path_when_exactly_two_odd_vertices_exist()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(v1, v2),
            new(v2, v3),
            new(v3, v4)
        ]);

        var result = graph.EulerianTraversal();

        await Assert.That(result.HasEulerianPath).IsTrue();
        await Assert.That(result.HasEulerianCircuit).IsFalse();
        await Assert.That(result.VertexPath).IsEquivalentTo([v1, v2, v3, v4], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Eulerian_traversal_reports_no_path_when_graph_has_more_than_two_odd_vertices()
    {
        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(new VertexId(1), new VertexId(2)),
            new(new VertexId(1), new VertexId(3)),
            new(new VertexId(1), new VertexId(4))
        ]);

        var result = graph.EulerianTraversal();

        await Assert.That(result.HasEulerianPath).IsFalse();
        await Assert.That(result.HasEulerianCircuit).IsFalse();
        await Assert.That(result.EdgePath).IsEmpty();
        await Assert.That(result.VertexPath).IsEmpty();
    }

    [Test]
    public async Task Eulerian_traversal_supports_class_vertices_and_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(a, b),
            new(b, c)
        ]);

        var result = graph.Algorithms().Structure().EulerianTraversal();

        await Assert.That(result.HasEulerianPath).IsTrue();
        await Assert.That(result.HasEulerianCircuit).IsFalse();
        await Assert.That(result.VertexPath.Select(vertex => vertex.Id).ToArray()).IsEquivalentTo(["A", "B", "C"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Connected_components_group_vertices_joined_by_any_path()
    {
        var graph = Graph.CreateUndirected<string>([("A", "B"), ("C", "D"), ("B", "E")]);
        graph.AddVertex("Z");

        var components = graph.ConnectedComponents();

        await Assert.That(components.ComponentCount).IsEqualTo(3);
        await Assert.That(components.Components[0]).IsEquivalentTo(["A", "B", "E"], CollectionOrdering.Matching);
        await Assert.That(components.Components[1]).IsEquivalentTo(["C", "D"], CollectionOrdering.Matching);
        await Assert.That(components.Components[2]).IsEquivalentTo(["Z"], CollectionOrdering.Matching);
        await Assert.That(components.GetComponentIndex("E")).IsEqualTo(components.GetComponentIndex("A"));
        await Assert.That(components.GetComponentIndex("C")).IsNotEqualTo(components.GetComponentIndex("A"));
        await Assert.That(components.TryGetComponentIndex("missing", out _)).IsFalse();
    }

    [Test]
    public async Task Connected_components_handle_self_loops_parallel_edges_and_an_empty_graph()
    {
        var graph = Graph.CreateUndirected<int>([(1, 1), (1, 2), (2, 1), (3, 3)]);

        var components = graph.ConnectedComponents();

        await SequenceAssert.AreEqual<int>([[1, 2], [3]], components.Components.Select(c => c.ToArray()));
        await Assert.That(Graph.CreateUndirected<int>().ConnectedComponents().ComponentCount).IsEqualTo(0);
    }

    [Test]
    public async Task Connected_components_are_reachable_through_the_facade()
    {
        var graph = Graph.CreateUndirected<string>([("A", "B"), ("C", "D")]);

        await Assert.That(graph.Algorithms().Structure().ConnectedComponents().ComponentCount).IsEqualTo(2);
    }

    [Test]
    public async Task Connected_components_match_the_weak_components_of_a_directed_copy()
    {
        var random = new Random(20261213);
        for (var round = 0; round < 200; round++)
        {
            var vertexCount = random.Next(1, 30);
            var edges = Enumerable.Range(0, random.Next(0, 40))
                .Select(_ => (random.Next(vertexCount), random.Next(vertexCount)))
                .ToArray();
            var undirected = Graph.CreateUndirected<int>();
            var directed = Graph.CreateDirected<int>();
            for (var v = 0; v < vertexCount; v++)
            {
                undirected.AddVertex(v);
                directed.AddVertex(v);
            }

            foreach (var edge in edges)
            {
                undirected.AddEdge(edge);
                directed.AddEdge(edge);
            }

            var expected = directed.WeaklyConnectedComponents().Components.Select(c => c.Order().ToArray()).ToArray();
            var actual = undirected.ConnectedComponents().Components.Select(c => c.Order().ToArray()).ToArray();
            await Assert.That(actual).IsEquivalentTo(expected, CollectionOrdering.Matching);
        }
    }
}
