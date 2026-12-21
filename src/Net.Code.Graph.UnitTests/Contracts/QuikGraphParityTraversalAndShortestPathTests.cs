using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.Traversal;

namespace Net.Code.Graph.UnitTests.Contracts;

/// <summary>
/// Parity-oriented contract tests inspired by selected QuikGraph tests:
/// - Algorithms/Search/BreadthFirstSearchAlgirthmTests.cs
/// - Algorithms/Search/DepthFirstSearchAlgorithmTests.cs
/// - Algorithms/ShortestPath/DijkstraShortestPathAlgorithmTests.cs
/// - Algorithms/ShortestPath/AStarShortestPathAlgorithmTests.cs
/// - Algorithms/ShortestPath/BellmanFordShortestPathAlgorithmTests.cs
/// </summary>
public sealed class QuikGraphParityTraversalAndShortestPathTests
{
    private readonly record struct VertexId(int Value);

    private readonly record struct WeightedStructEdge(VertexId Source, VertexId Target, double Weight) : IEdge<VertexId>;

    private sealed record VertexNode(string Id);

    private sealed class WeightedNodeEdge(VertexNode source, VertexNode target, double weight) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;

        public double Weight { get; } = weight;
    }

    [Test]
    public async Task Breadth_first_visits_only_vertices_reachable_from_root_component()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);
        var v5 = new VertexId(5);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, 1));
        graph.AddEdge(new WeightedStructEdge(v4, v5, 1));

        var traversal = graph.BreadthFirst(v1);

        await Assert.That(traversal.VisitOrder).IsEquivalentTo([v1, v2, v3], CollectionOrdering.Matching);
        await Assert.That(traversal.VisitOrder).DoesNotContain(v4);
        await Assert.That(traversal.VisitOrder).DoesNotContain(v5);
    }

    [Test]
    public async Task Depth_first_visits_only_vertices_reachable_from_root_component()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);
        var v5 = new VertexId(5);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, 1));
        graph.AddEdge(new WeightedStructEdge(v4, v5, 1));

        var traversal = graph.DepthFirst(v1);

        await Assert.That(traversal.VisitOrder).IsEquivalentTo([v1, v2, v3], CollectionOrdering.Matching);
        await Assert.That(traversal.VisitOrder).DoesNotContain(v4);
        await Assert.That(traversal.VisitOrder).DoesNotContain(v5);
    }

    [Test]
    public async Task Dijkstra_line_graph_contract_matches_reference_behavior()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, 1));

        var result = graph.Dijkstra(v1, edge => edge.Weight);

        await Assert.That(result.DistanceTo(v1)).IsEqualTo(0d);
        await Assert.That(result.DistanceTo(v2)).IsEqualTo(1d);
        await Assert.That(result.DistanceTo(v3)).IsEqualTo(2d);
        await Assert.That(result.TryGetPath(v3, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([v1, v2, v3], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Dijkstra_double_line_prefers_direct_path_when_cost_is_lower()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));
        graph.AddEdge(new WeightedStructEdge(v2, v3, 1));
        graph.AddEdge(new WeightedStructEdge(v1, v3, 1));

        var result = graph.Dijkstra(v1, edge => edge.Weight);

        await Assert.That(result.TryGetPath(v3, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([v1, v3], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Dijkstra_throws_when_weight_is_negative()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);

        graph.AddEdge(new WeightedStructEdge(v1, v2, -1));

        var exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Dijkstra(v1, edge => edge.Weight));
        await Assert.That(exception.ParamName).IsEqualTo("weight");
    }

    [Test]
    public async Task Dijkstra_throws_when_weight_is_positive_infinity()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);

        graph.AddEdge(new WeightedStructEdge(v1, v2, double.PositiveInfinity));

        var exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.Dijkstra(v1, edge => edge.Weight));
        await Assert.That(exception.ParamName).IsEqualTo("weight");
    }

    [Test]
    public async Task Astar_throws_when_weight_is_negative()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);

        graph.AddEdge(new WeightedStructEdge(v1, v2, -1));

        var exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => graph.AStar(v1, v2, edge => edge.Weight, _ => 0));
        await Assert.That(exception.ParamName).IsEqualTo("weight");
    }

    [Test]
    public async Task Astar_throws_when_heuristic_is_not_finite()
    {
        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);

        graph.AddEdge(new WeightedStructEdge(v1, v2, 1));

        var exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => graph.AStar(v1, v2, edge => edge.Weight, _ => double.PositiveInfinity));
        await Assert.That(exception.ParamName).IsEqualTo("heuristic");
    }

    [Test]
    public async Task Bellman_ford_sets_negative_cycle_flag_only_when_reachable_cycle_exists()
    {
        var source = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        var withoutCycle = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        withoutCycle.AddEdge(new WeightedStructEdge(source, v2, 12));
        withoutCycle.AddEdge(new WeightedStructEdge(v2, v3, -23));
        withoutCycle.AddEdge(new WeightedStructEdge(v3, v4, -34));

        var withoutCycleResult = withoutCycle.BellmanFord(source, edge => edge.Weight);
        await Assert.That(withoutCycleResult.HasNegativeCycle).IsFalse();

        var withCycle = Graph.CreateDirected<VertexId, WeightedStructEdge>();
        withCycle.AddEdge(new WeightedStructEdge(source, v2, 12));
        withCycle.AddEdge(new WeightedStructEdge(v2, v3, -23));
        withCycle.AddEdge(new WeightedStructEdge(v3, v4, -34));
        withCycle.AddEdge(new WeightedStructEdge(v4, source, 41));

        var withCycleResult = withCycle.BellmanFord(source, edge => edge.Weight);
        await Assert.That(withCycleResult.HasNegativeCycle).IsTrue();
        await Assert.That(withCycleResult.NegativeCycleVertices).IsNotEmpty();
    }

    [Test]
    public async Task Dijkstra_supports_class_vertices_and_class_edges_in_contract_scenarios()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateDirected<VertexNode, WeightedNodeEdge>();
        graph.AddEdge(new WeightedNodeEdge(a, b, 3));
        graph.AddEdge(new WeightedNodeEdge(b, c, 2));
        graph.AddEdge(new WeightedNodeEdge(a, c, 10));

        var result = graph.Dijkstra(a, edge => edge.Weight);

        await Assert.That(result.TryGetPath(c, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([a, b, c], CollectionOrdering.Matching);
        await Assert.That(result.DistanceTo(c)).IsEqualTo(5d);
    }
}
