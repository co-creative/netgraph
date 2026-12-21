using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class DagShortestPathTests
{
    private readonly record struct VertexId(int Value);

    private readonly record struct WeightedEdge(VertexId Source, VertexId Target, double Weight) : IEdge<VertexId>;

    private sealed record VertexNode(string Id);

    private sealed class WeightedNodeEdge(VertexNode source, VertexNode target, double weight) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;

        public double Weight { get; } = weight;
    }

    [Test]
    public async Task Dag_shortest_paths_returns_expected_result_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        var graph = Graph.CreateDirected<VertexId, WeightedEdge>();
        graph.AddEdge(new WeightedEdge(v1, v2, 2));
        graph.AddEdge(new WeightedEdge(v1, v3, 5));
        graph.AddEdge(new WeightedEdge(v2, v3, -1));
        graph.AddEdge(new WeightedEdge(v2, v4, 3));
        graph.AddEdge(new WeightedEdge(v3, v4, 2));

        var result = graph.DagShortestPaths(v1, edge => edge.Weight);

        await Assert.That(result.TryGetPath(v4, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([v1, v2, v3, v4], CollectionOrdering.Matching);
        await Assert.That(result.DistanceTo(v4)).IsEqualTo(3d);
    }

    [Test]
    public async Task Dag_shortest_paths_supports_class_vertices_and_class_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var graph = Graph.CreateDirected<VertexNode, WeightedNodeEdge>();
        graph.AddEdge(new WeightedNodeEdge(a, b, 1));
        graph.AddEdge(new WeightedNodeEdge(a, c, 4));
        graph.AddEdge(new WeightedNodeEdge(b, c, 2));
        graph.AddEdge(new WeightedNodeEdge(c, d, 1));

        var result = graph.DagShortestPaths(a, edge => edge.Weight);

        await Assert.That(result.TryGetPath(d, out var path)).IsTrue();
        await Assert.That(path).IsEquivalentTo([a, b, c, d], CollectionOrdering.Matching);
        await Assert.That(result.DistanceTo(d)).IsEqualTo(4d);
    }

    [Test]
    public async Task Dag_shortest_paths_throws_when_graph_contains_cycle()
    {
        var graph = Graph.CreateDirected<int>();
        graph.AddEdge(new Edge<int>(1, 2));
        graph.AddEdge(new Edge<int>(2, 1));

        var exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => graph.DagShortestPaths(1, _ => 1d));

        await Assert.That(exception.Message).Contains("acyclic", StringComparison.OrdinalIgnoreCase);
    }

    [Test]
    public async Task Dag_shortest_paths_throws_when_source_is_missing()
    {
        var graph = Graph.CreateDirected<int>();

        var exception = Assert.ThrowsExactly<ArgumentException>(
            () => graph.DagShortestPaths(1, _ => 1d));

        await Assert.That(exception.ParamName).IsEqualTo("source");
    }
}
