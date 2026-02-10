using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Ergonomics;

public sealed class DocumentationExamplesTests
{
    private sealed class WeightedEdge(int source, int target, double weight) : IEdge<int>
    {
        public int Source { get; } = source;

        public int Target { get; } = target;

        public double Weight { get; } = weight;
    }

    private sealed class CapacityEdge(int source, int target, double capacity) : IEdge<int>
    {
        public int Source { get; } = source;

        public int Target { get; } = target;

        public double Capacity { get; } = capacity;
    }

    private readonly record struct WeightedUndirectedEdge(int Source, int Target, double Weight) : IEdge<int>;

    [Fact]
    public void Quickstart_traversal_example_runs()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(1, 3),
            new Edge<int>(2, 4));

        var bfs = graph.Algorithms().Traversal().BreadthFirst(1);

        Assert.Equal([1, 2, 3, 4], bfs.VisitOrder);
    }

    [Fact]
    public void Quickstart_dijkstra_example_runs()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(1, 2, 1));
        graph.AddEdge(new WeightedEdge(2, 3, 2));
        graph.AddEdge(new WeightedEdge(1, 3, 10));

        var paths = graph.Algorithms().ShortestPath().Dijkstra(1, edge => edge.Weight);

        Assert.True(paths.TryGetPath(3, out var path));
        Assert.Equal([1, 2, 3], path);
    }

    [Fact]
    public void Quickstart_structure_example_runs()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3),
            new Edge<int>(4, 5));

        var components = graph.Algorithms().Structure().WeaklyConnectedComponents();

        Assert.Equal(2, components.ComponentCount);
    }

    [Fact]
    public void Quickstart_mst_example_runs()
    {
        var graph = Graph.CreateUndirected<int, WeightedUndirectedEdge>();
        graph.AddEdge(new WeightedUndirectedEdge(1, 2, 1));
        graph.AddEdge(new WeightedUndirectedEdge(2, 3, 2));
        graph.AddEdge(new WeightedUndirectedEdge(1, 3, 5));

        var mst = graph.KruskalMinimumSpanningForest(edge => edge.Weight);

        Assert.Equal(3d, mst.TotalWeight);
    }

    [Fact]
    public void Quickstart_graphml_example_runs()
    {
        var graph = Graph.FromEdges(
            new Edge<int>(1, 2),
            new Edge<int>(2, 3));

        var xml = GraphMlSerializer.WriteDirected(graph, value => value.ToString());
        var roundTripped = GraphMlSerializer.ReadDirected(xml, int.Parse);

        Assert.Equal(3, roundTripped.VertexCount);
        Assert.Equal(2, roundTripped.EdgeCount);
    }

    [Fact]
    public void Quickstart_dag_shortest_path_example_runs()
    {
        var graph = Graph.CreateDirected<int, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(1, 2, 2));
        graph.AddEdge(new WeightedEdge(1, 3, 5));
        graph.AddEdge(new WeightedEdge(2, 3, -1));
        graph.AddEdge(new WeightedEdge(3, 4, 2));

        var result = graph.Algorithms().ShortestPath().DagShortestPaths(1, edge => edge.Weight);

        Assert.Equal(3d, result.GetDistance(4));
    }

    [Fact]
    public void Quickstart_max_flow_example_runs()
    {
        var graph = Graph.CreateDirected<int, CapacityEdge>();
        graph.AddEdge(new CapacityEdge(1, 2, 3));
        graph.AddEdge(new CapacityEdge(1, 3, 2));
        graph.AddEdge(new CapacityEdge(2, 4, 3));
        graph.AddEdge(new CapacityEdge(3, 4, 3));

        var result = graph.Algorithms().Flow().EdmondsKarpMaxFlow(1, 4, edge => edge.Capacity);

        Assert.Equal(5d, result.MaxFlow);
    }
}
