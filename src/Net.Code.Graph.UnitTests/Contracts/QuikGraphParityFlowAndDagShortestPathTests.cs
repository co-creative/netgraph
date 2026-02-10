using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.UnitTests.Contracts;

/// <summary>
/// Parity-oriented tests inspired by selected QuikGraph contracts:
/// - Algorithms/MaximumFlow/EdmondsKarpMaximumFlowAlgorithmTests.cs
/// - Algorithms/ShortestPath/DagShortestPathAlgorithmTests.cs
/// </summary>
public sealed class QuikGraphParityFlowAndDagShortestPathTests
{
    private readonly record struct VertexId(int Value);

    private readonly record struct WeightedEdge(VertexId Source, VertexId Target, double Value) : IEdge<VertexId>;

    [Fact]
    public void Edmonds_karp_simple_flow_contract()
    {
        var source = new VertexId(1);
        var sink = new VertexId(4);
        var graph = Graph.CreateDirected<VertexId, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(new VertexId(1), new VertexId(2), 3));
        graph.AddEdge(new WeightedEdge(new VertexId(1), new VertexId(3), 4));
        graph.AddEdge(new WeightedEdge(new VertexId(2), new VertexId(3), 1));
        graph.AddEdge(new WeightedEdge(new VertexId(2), new VertexId(4), 2));
        graph.AddEdge(new WeightedEdge(new VertexId(3), new VertexId(4), 3));

        var result = graph.EdmondsKarpMaxFlow(source, sink, edge => edge.Value);

        Assert.Equal(5d, result.MaxFlow);
    }

    [Fact]
    public void Dag_shortest_paths_matches_dijkstra_on_dag_with_non_negative_weights()
    {
        var source = new VertexId(1);
        var target = new VertexId(6);

        var graph = Graph.CreateDirected<VertexId, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(new VertexId(1), new VertexId(2), 1));
        graph.AddEdge(new WeightedEdge(new VertexId(1), new VertexId(3), 3));
        graph.AddEdge(new WeightedEdge(new VertexId(2), new VertexId(4), 4));
        graph.AddEdge(new WeightedEdge(new VertexId(2), new VertexId(5), 2));
        graph.AddEdge(new WeightedEdge(new VertexId(5), new VertexId(6), 1));
        graph.AddEdge(new WeightedEdge(new VertexId(3), new VertexId(6), 5));

        var dag = graph.DagShortestPaths(source, edge => edge.Value);
        var dijkstra = graph.Dijkstra(source, edge => edge.Value);

        Assert.Equal(dijkstra.GetDistance(target), dag.GetDistance(target));
        Assert.True(dag.TryGetPath(target, out var path));
        Assert.Equal([new VertexId(1), new VertexId(2), new VertexId(5), new VertexId(6)], path);
    }
}
