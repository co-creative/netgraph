using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.Traversal;

namespace Net.Code.Graph.UnitTests.Ergonomics;

public sealed class GraphFacadeCreationTests
{
    private readonly record struct VertexId(int Value);

    private sealed record VertexNode(string Id);

    private sealed class NodeClassEdge(VertexNode source, VertexNode target) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;
    }

    [Test]
    public async Task Create_undirected_uses_default_edge_type()
    {
        var graph = Graph.CreateUndirected<int>();

        graph.AddEdge(new Edge<int>(1, 2));

        await Assert.That(graph.VertexCount).IsEqualTo(2);
        await Assert.That(graph.EdgeCount).IsEqualTo(1);
    }

    [Test]
    public async Task Create_undirected_supports_custom_edge_type()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var graph = Graph.CreateUndirected<VertexNode, NodeClassEdge>();

        graph.AddEdge(new NodeClassEdge(a, b));

        await Assert.That(graph.VertexCount).IsEqualTo(2);
        await Assert.That(graph.EdgeCount).IsEqualTo(1);
    }

    [Test]
    public async Task Create_undirected_supports_collection_expression_edges()
    {
        var k4 = Graph.CreateUndirected<string>(
        [
            new("A", "B"),
            new("A", "C"),
            new("A", "D"),
            new("B", "C"),
            new("B", "D"),
            new("C", "D")
        ]);

        await Assert.That(k4.VertexCount).IsEqualTo(4);
        await Assert.That(k4.EdgeCount).IsEqualTo(6);
    }

    [Test]
    public async Task Create_undirected_supports_collection_expression_custom_edges()
    {
        var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2),
            new(1, 3, 3)
        ]);

        await Assert.That(graph.VertexCount).IsEqualTo(3);
        await Assert.That(graph.EdgeCount).IsEqualTo(3);
    }

    [Test]
    public async Task From_edges_default_overload_creates_directed_graph()
    {
        var graph = Graph.FromEdges(
            new Edge<VertexId>(new VertexId(1), new VertexId(2)),
            new Edge<VertexId>(new VertexId(2), new VertexId(3)));

        await Assert.That(graph.VertexCount).IsEqualTo(3);
        await Assert.That(graph.EdgeCount).IsEqualTo(2);
    }

    [Test]
    public async Task Algorithms_facade_exposes_traversal_chain()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(1, 3),
            new Edge<int>(2, 4));

        var result = graph.Algorithms().Traversal().BreadthFirst(1);

        await Assert.That(result.VisitOrder).IsEquivalentTo([1, 2, 3, 4], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Algorithms_facade_exposes_structure_chain()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3),
            new Edge<int>(4, 5));

        var result = graph.Algorithms().Structure().WeaklyConnectedComponents();

        await Assert.That(result.ComponentCount).IsEqualTo(2);
        await Assert.That(result.Components[0]).IsEquivalentTo([1, 2, 3], CollectionOrdering.Matching);
        await Assert.That(result.Components[1]).IsEquivalentTo([4, 5], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Algorithms_facade_exposes_flow_chain()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(1, 2, 3));
        graph.AddEdge(new WeightedEdge(1, 3, 2));
        graph.AddEdge(new WeightedEdge(2, 4, 3));
        graph.AddEdge(new WeightedEdge(3, 4, 3));

        var result = graph.Algorithms().Flow().EdmondsKarp(1, 4, edge => edge.Capacity);

        await Assert.That(result.MaxFlow).IsEqualTo(5d);
    }

    [Test]
    public async Task Undirected_algorithms_facade_exposes_structure_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4)
        ]);

        var cutVertices = graph.Algorithms().Structure().ArticulationPoints();

        await Assert.That(cutVertices).IsEquivalentTo([2, 3], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Undirected_algorithms_facade_exposes_matching_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4)
        ]);

        var matching = graph.Algorithms().Matching().GreedyMaximal();

        await Assert.That(matching.Size).IsEqualTo(2);
    }

    [Test]
    public async Task Undirected_algorithms_facade_exposes_hopcroft_karp_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 4),
            new(1, 5),
            new(2, 4),
            new(2, 6),
            new(3, 5),
            new(3, 6)
        ]);

        var matching = graph.Algorithms().Matching().HopcroftKarp(vertex => vertex <= 3);

        await Assert.That(matching.Size).IsEqualTo(3);
    }

    [Test]
    public async Task Undirected_algorithms_facade_exposes_eulerian_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 1)
        ]);

        var traversal = graph.Algorithms().Structure().EulerianTraversal();

        await Assert.That(traversal.HasEulerianCircuit).IsTrue();
    }

    [Test]
    public async Task Undirected_algorithms_facade_exposes_coloring_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 1)
        ]);

        var coloring = graph.Algorithms().Coloring().Greedy();

        await Assert.That(coloring.ColorCount).IsEqualTo(3);
    }

    [Test]
    public async Task Undirected_algorithms_facade_exposes_resilience_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4)
        ]);

        var resilience = graph.Algorithms().Resilience().Connectivity();

        await Assert.That(resilience.EdgeConnectivity).IsEqualTo(1);
        await Assert.That(resilience.VertexConnectivity).IsEqualTo(1);
    }

    [Test]
    public async Task Algorithms_facade_exposes_ranking_chain()
    {
        var graph = Graph.CreateDirected<int>(
        [
            new(1, 2),
            new(2, 1),
            new(1, 3)
        ]);

        var pageRank = graph.Algorithms().Ranking().PageRank();

        await Assert.That(pageRank.Converged).IsTrue();
        await Assert.That(pageRank.GetScore(1) > pageRank.GetScore(3)).IsTrue();
    }

    [Test]
    public async Task Algorithms_facade_exposes_measurements_chain()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2)
        ]);

        var measurements = graph.Algorithms().Measurements();

        await Assert.That(measurements.Eccentricity(1, edge => edge.Capacity)).IsEqualTo(3d);
        await Assert.That(measurements.Diameter(edge => edge.Capacity)).IsEqualTo(double.PositiveInfinity);
    }

    [Test]
    public async Task Algorithms_facade_exposes_dag_shortest_path_chain()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(1, 2, 2));
        graph.AddEdge(new WeightedEdge(1, 3, 5));
        graph.AddEdge(new WeightedEdge(2, 4, 1));
        graph.AddEdge(new WeightedEdge(3, 4, 3));

        var result = graph.Algorithms().ShortestPath().DagShortestPaths(1, edge => edge.Capacity);

        await Assert.That(result.DistanceTo(4)).IsEqualTo(3d);
    }

    [Test]
    public async Task Algorithms_facade_exposes_all_pairs_shortest_path_chain()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2),
            new(1, 3, 10)
        ]);

        var result = graph.Algorithms().ShortestPath().FloydWarshall(edge => edge.Capacity);

        await Assert.That(result.DistanceBetween(1, 3)).IsEqualTo(3d);
    }

    [Test]
    public async Task Undirected_algorithms_facade_exposes_spanning_tree_chain()
    {
        var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2),
            new(1, 3, 4)
        ]);

        var result = graph.Algorithms().SpanningTrees().Prim(edge => edge.Weight);

        await Assert.That(result.Edges.Count).IsEqualTo(2);
        await Assert.That(result.TotalWeight).IsEqualTo(3d);
    }

    private sealed class WeightedEdge(int source, int target, double capacity) : IEdge<int>
    {
        public int Source { get; } = source;

        public int Target { get; } = target;

        public double Capacity { get; } = capacity;
    }

    private readonly record struct WeightedUndirectedEdge(int Source, int Target, double Weight) : IEdge<int>;
}
