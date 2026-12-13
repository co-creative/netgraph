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

    [Fact]
    public void Create_undirected_uses_default_edge_type()
    {
        var graph = Graph.CreateUndirected<int>();

        graph.AddEdge(new Edge<int>(1, 2));

        Assert.Equal(2, graph.VertexCount);
        Assert.Equal(1, graph.EdgeCount);
    }

    [Fact]
    public void Create_undirected_supports_custom_edge_type()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var graph = Graph.CreateUndirected<VertexNode, NodeClassEdge>();

        graph.AddEdge(new NodeClassEdge(a, b));

        Assert.Equal(2, graph.VertexCount);
        Assert.Equal(1, graph.EdgeCount);
    }

    [Fact]
    public void Create_undirected_supports_collection_expression_edges()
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

        Assert.Equal(4, k4.VertexCount);
        Assert.Equal(6, k4.EdgeCount);
    }

    [Fact]
    public void Create_undirected_supports_collection_expression_custom_edges()
    {
        var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2),
            new(1, 3, 3)
        ]);

        Assert.Equal(3, graph.VertexCount);
        Assert.Equal(3, graph.EdgeCount);
    }

    [Fact]
    public void From_edges_default_overload_creates_directed_graph()
    {
        var graph = Graph.FromEdges(
            new Edge<VertexId>(new VertexId(1), new VertexId(2)),
            new Edge<VertexId>(new VertexId(2), new VertexId(3)));

        Assert.Equal(3, graph.VertexCount);
        Assert.Equal(2, graph.EdgeCount);
    }

    [Fact]
    public void Algorithms_facade_exposes_traversal_chain()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(1, 3),
            new Edge<int>(2, 4));

        var result = graph.Algorithms().Traversal().BreadthFirst(1);

        Assert.Equal([1, 2, 3, 4], result.VisitOrder);
    }

    [Fact]
    public void Algorithms_facade_exposes_structure_chain()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3),
            new Edge<int>(4, 5));

        var result = graph.Algorithms().Structure().WeaklyConnectedComponents();

        Assert.Equal(2, result.ComponentCount);
        Assert.Equal([1, 2, 3], result.Components[0]);
        Assert.Equal([4, 5], result.Components[1]);
    }

    [Fact]
    public void Algorithms_facade_exposes_flow_chain()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(1, 2, 3));
        graph.AddEdge(new WeightedEdge(1, 3, 2));
        graph.AddEdge(new WeightedEdge(2, 4, 3));
        graph.AddEdge(new WeightedEdge(3, 4, 3));

        var result = graph.Algorithms().Flow().EdmondsKarp(1, 4, edge => edge.Capacity);

        Assert.Equal(5d, result.MaxFlow);
    }

    [Fact]
    public void Undirected_algorithms_facade_exposes_structure_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4)
        ]);

        var cutVertices = graph.Algorithms().Structure().ArticulationPoints();

        Assert.Equal([2, 3], cutVertices);
    }

    [Fact]
    public void Undirected_algorithms_facade_exposes_matching_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4)
        ]);

        var matching = graph.Algorithms().Matching().GreedyMaximal();

        Assert.Equal(2, matching.Size);
    }

    [Fact]
    public void Undirected_algorithms_facade_exposes_hopcroft_karp_chain()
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

        Assert.Equal(3, matching.Size);
    }

    [Fact]
    public void Undirected_algorithms_facade_exposes_eulerian_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 1)
        ]);

        var traversal = graph.Algorithms().Structure().EulerianTraversal();

        Assert.True(traversal.HasEulerianCircuit);
    }

    [Fact]
    public void Undirected_algorithms_facade_exposes_coloring_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 1)
        ]);

        var coloring = graph.Algorithms().Coloring().Greedy();

        Assert.Equal(3, coloring.ColorCount);
    }

    [Fact]
    public void Undirected_algorithms_facade_exposes_resilience_chain()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(2, 3),
            new(3, 4)
        ]);

        var resilience = graph.Algorithms().Resilience().Connectivity();

        Assert.Equal(1, resilience.EdgeConnectivity);
        Assert.Equal(1, resilience.VertexConnectivity);
    }

    [Fact]
    public void Algorithms_facade_exposes_ranking_chain()
    {
        var graph = Graph.CreateDirected<int>(
        [
            new(1, 2),
            new(2, 1),
            new(1, 3)
        ]);

        var pageRank = graph.Algorithms().Ranking().PageRank();

        Assert.True(pageRank.Converged);
        Assert.True(pageRank.GetScore(1) > pageRank.GetScore(3));
    }

    [Fact]
    public void Algorithms_facade_exposes_measurements_chain()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2)
        ]);

        var measurements = graph.Algorithms().Measurements();

        Assert.Equal(3d, measurements.Eccentricity(1, edge => edge.Capacity));
        Assert.Equal(double.PositiveInfinity, measurements.Diameter(edge => edge.Capacity));
    }

    [Fact]
    public void Algorithms_facade_exposes_dag_shortest_path_chain()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(1, 2, 2));
        graph.AddEdge(new WeightedEdge(1, 3, 5));
        graph.AddEdge(new WeightedEdge(2, 4, 1));
        graph.AddEdge(new WeightedEdge(3, 4, 3));

        var result = graph.Algorithms().ShortestPath().DagShortestPaths(1, edge => edge.Capacity);

        Assert.Equal(3d, result.DistanceTo(4));
    }

    [Fact]
    public void Algorithms_facade_exposes_all_pairs_shortest_path_chain()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2),
            new(1, 3, 10)
        ]);

        var result = graph.Algorithms().ShortestPath().FloydWarshall(edge => edge.Capacity);

        Assert.Equal(3d, result.DistanceBetween(1, 3));
    }

    [Fact]
    public void Undirected_algorithms_facade_exposes_spanning_tree_chain()
    {
        var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>(
        [
            new(1, 2, 1),
            new(2, 3, 2),
            new(1, 3, 4)
        ]);

        var result = graph.Algorithms().SpanningTrees().Prim(edge => edge.Weight);

        Assert.Equal(2, result.Edges.Count);
        Assert.Equal(3d, result.TotalWeight);
    }

    private sealed class WeightedEdge(int source, int target, double capacity) : IEdge<int>
    {
        public int Source { get; } = source;

        public int Target { get; } = target;

        public double Capacity { get; } = capacity;
    }

    private readonly record struct WeightedUndirectedEdge(int Source, int Target, double Weight) : IEdge<int>;
}
