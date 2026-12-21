using Net.Code.Graph.Algorithms.Flow;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class MaximumFlowAlgorithmsTests
{
    private readonly record struct VertexId(int Value);

    private readonly record struct CapacityEdge(VertexId Source, VertexId Target, double Capacity) : IEdge<VertexId>;

    private sealed record VertexNode(string Id);

    private sealed class NodeCapacityEdge(VertexNode source, VertexNode target, double capacity) : IEdge<VertexNode>
    {
        public VertexNode Source { get; } = source;

        public VertexNode Target { get; } = target;

        public double Capacity { get; } = capacity;
    }

    [Test]
    public async Task Edmonds_karp_returns_expected_max_flow_and_min_cut_for_record_struct_models()
    {
        var s = new VertexId(1);
        var a = new VertexId(2);
        var b = new VertexId(3);
        var t = new VertexId(4);

        var graph = Graph.CreateDirected<VertexId, CapacityEdge>();
        graph.AddEdge(new CapacityEdge(s, a, 3));
        graph.AddEdge(new CapacityEdge(s, b, 2));
        graph.AddEdge(new CapacityEdge(a, b, 1));
        graph.AddEdge(new CapacityEdge(a, t, 2));
        graph.AddEdge(new CapacityEdge(b, t, 3));

        var result = graph.EdmondsKarpMaxFlow(s, t, edge => edge.Capacity);

        await Assert.That(result.MaxFlow).IsEqualTo(5d);
        await Assert.That(result.EdgeFlows.Where(item => item.Edge.Source == s).Sum(item => item.Flow)).IsEqualTo(5d);
        await Assert.That(result.MinCutEdges).Contains(edge => edge.Source == s && edge.Target == a);
        await Assert.That(result.MinCutEdges).Contains(edge => edge.Source == s && edge.Target == b);
        await Assert.That(result.SourcePartition).Contains(s);
        await Assert.That(result.SinkPartition).Contains(t);
    }

    [Test]
    public async Task Edmonds_karp_supports_class_vertices_and_class_edges()
    {
        var s = new VertexNode("S");
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var t = new VertexNode("T");

        var graph = Graph.CreateDirected<VertexNode, NodeCapacityEdge>();
        graph.AddEdge(new NodeCapacityEdge(s, a, 4));
        graph.AddEdge(new NodeCapacityEdge(s, b, 2));
        graph.AddEdge(new NodeCapacityEdge(a, b, 1));
        graph.AddEdge(new NodeCapacityEdge(a, t, 2));
        graph.AddEdge(new NodeCapacityEdge(b, t, 3));

        var result = graph.EdmondsKarpMaxFlow(s, t, edge => edge.Capacity);

        await Assert.That(result.MaxFlow).IsEqualTo(5d);
        await Assert.That(result.SourcePartition).Contains(s);
        await Assert.That(result.SinkPartition).Contains(t);
    }

    [Test]
    public void Edmonds_karp_throws_when_source_equals_sink()
    {
        var source = new VertexId(1);
        var graph = Graph.CreateDirected<VertexId, CapacityEdge>();
        graph.AddVertex(source);

        Assert.ThrowsExactly<ArgumentException>(() => graph.EdmondsKarpMaxFlow(source, source, edge => edge.Capacity));
    }

    [Test]
    public async Task Edmonds_karp_throws_when_capacity_is_negative()
    {
        var s = new VertexId(1);
        var t = new VertexId(2);
        var graph = Graph.CreateDirected<VertexId, CapacityEdge>();
        graph.AddEdge(new CapacityEdge(s, t, -1));

        var exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => graph.EdmondsKarpMaxFlow(s, t, edge => edge.Capacity));

        await Assert.That(exception.ParamName).IsEqualTo("capacitySelector");
    }

    [Test]
    public async Task Edmonds_karp_throws_when_source_or_sink_missing()
    {
        var s = new VertexId(1);
        var t = new VertexId(2);
        var graph = Graph.CreateDirected<VertexId, CapacityEdge>();
        graph.AddVertex(s);

        var sourceException = Assert.ThrowsExactly<ArgumentException>(
            () => graph.EdmondsKarpMaxFlow(new VertexId(99), t, edge => edge.Capacity));
        await Assert.That(sourceException.ParamName).IsEqualTo("source");

        var sinkException = Assert.ThrowsExactly<ArgumentException>(
            () => graph.EdmondsKarpMaxFlow(s, t, edge => edge.Capacity));
        await Assert.That(sinkException.ParamName).IsEqualTo("sink");
    }
}
