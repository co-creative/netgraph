using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class ShortestPathAlgorithmsTests
{
    private readonly record struct VertexId(int Value);

    private sealed record VertexNode(string Id);

    private sealed class WeightedStructVertexEdge(VertexId source, VertexId target, double weight) : IEdge<VertexId>
    {
        public VertexId Source { get; } = source;

        public VertexId Target { get; } = target;

        public double Weight { get; } = weight;
    }

    private sealed class WeightedNodeEdge(VertexNode source, VertexNode target, double weight) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;

        public double Weight { get; } = weight;
    }

    [Test]
    public async Task Dijkstra_returns_expected_path_and_distance_for_record_struct_vertices()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructVertexEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        graph.AddEdge(new WeightedStructVertexEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructVertexEdge(v1, v3, 4));
        graph.AddEdge(new WeightedStructVertexEdge(v2, v3, 2));
        graph.AddEdge(new WeightedStructVertexEdge(v2, v4, 5));
        graph.AddEdge(new WeightedStructVertexEdge(v3, v4, 1));

        var result = graph.Dijkstra(v1, edge => edge.Weight);

        await Assert.That(result.TryGetPath(v4, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([v1, v2, v3, v4], CollectionOrdering.Matching);
        await Assert.That(result.DistanceTo(v4)).IsEqualTo(4d);
    }

    [Test]
    public async Task Dijkstra_supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateDirected<VertexNode, WeightedNodeEdge>();
        graph.AddEdge(new WeightedNodeEdge(a, b, 2));
        graph.AddEdge(new WeightedNodeEdge(a, c, 8));
        graph.AddEdge(new WeightedNodeEdge(b, c, 3));

        var result = graph.Dijkstra(a, edge => edge.Weight);

        await Assert.That(result.TryGetPath(c, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([a, b, c], CollectionOrdering.Matching);
        await Assert.That(result.DistanceTo(c)).IsEqualTo(5d);
    }

    [Test]
    public async Task Dijkstra_reports_unreachable_vertex()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructVertexEdge>();
        var source = new VertexId(1);
        var reachable = new VertexId(2);
        var unreachable = new VertexId(3);

        graph.AddEdge(new WeightedStructVertexEdge(source, reachable, 1));
        graph.AddVertex(unreachable);

        var result = graph.Dijkstra(source, edge => edge.Weight);

        await Assert.That(result.TryGetPath(unreachable, out _)).IsFalse();
        await Assert.That(result.DistanceTo(unreachable)).IsNull();
    }

    [Test]
    public async Task Astar_with_zero_heuristic_matches_dijkstra_distance()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructVertexEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        graph.AddEdge(new WeightedStructVertexEdge(v1, v2, 2));
        graph.AddEdge(new WeightedStructVertexEdge(v1, v3, 5));
        graph.AddEdge(new WeightedStructVertexEdge(v2, v4, 2));
        graph.AddEdge(new WeightedStructVertexEdge(v3, v4, 1));

        var dijkstra = graph.Dijkstra(v1, edge => edge.Weight);
        var astar = graph.AStar(v1, v4, edge => edge.Weight, _ => 0d);

        await Assert.That(astar.DistanceTo(v4)).IsEqualTo(dijkstra.DistanceTo(v4));
    }

    [Test]
    public async Task Dijkstra_uses_deterministic_tie_breaking_based_on_discovery_order()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructVertexEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        graph.AddEdge(new WeightedStructVertexEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructVertexEdge(v1, v3, 1));
        graph.AddEdge(new WeightedStructVertexEdge(v2, v4, 1));
        graph.AddEdge(new WeightedStructVertexEdge(v3, v4, 1));

        var result = graph.Dijkstra(v1, edge => edge.Weight);

        await Assert.That(result.TryGetPath(v4, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([v1, v2, v4], CollectionOrdering.Matching);
    }
}
