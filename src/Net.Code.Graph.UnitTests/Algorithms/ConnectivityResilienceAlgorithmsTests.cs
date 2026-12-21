using Net.Code.Graph.Algorithms.Resilience;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class ConnectivityResilienceAlgorithmsTests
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
    public async Task Connectivity_resilience_returns_expected_values_for_record_struct_models()
    {
        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(new VertexId(1), new VertexId(2)),
            new(new VertexId(2), new VertexId(3)),
            new(new VertexId(3), new VertexId(4))
        ]);

        var resilience = graph.ConnectivityResilience();

        await Assert.That(resilience.IsConnected).IsTrue();
        await Assert.That(resilience.EdgeConnectivity).IsEqualTo(1);
        await Assert.That(resilience.VertexConnectivity).IsEqualTo(1);
    }

    [Test]
    public async Task Connectivity_resilience_handles_complete_graph()
    {
        var graph = Graph.CreateUndirected<int>(
        [
            new(1, 2),
            new(1, 3),
            new(1, 4),
            new(2, 3),
            new(2, 4),
            new(3, 4)
        ]);

        var resilience = graph.ConnectivityResilience();

        await Assert.That(resilience.IsConnected).IsTrue();
        await Assert.That(resilience.EdgeConnectivity).IsEqualTo(3);
        await Assert.That(resilience.VertexConnectivity).IsEqualTo(3);
    }

    [Test]
    public async Task Connectivity_resilience_returns_zero_values_for_disconnected_graph()
    {
        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(new VertexId(1), new VertexId(2)),
            new(new VertexId(3), new VertexId(4))
        ]);

        var resilience = graph.ConnectivityResilience();

        await Assert.That(resilience.IsConnected).IsFalse();
        await Assert.That(resilience.EdgeConnectivity).IsEqualTo(0);
        await Assert.That(resilience.VertexConnectivity).IsEqualTo(0);
    }

    [Test]
    public async Task Connectivity_resilience_supports_class_vertices_and_edges_through_facade()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(a, b),
            new(b, c),
            new(c, d),
            new(d, a)
        ]);

        var resilience = graph.Algorithms().Resilience().Connectivity();

        await Assert.That(resilience.IsConnected).IsTrue();
        await Assert.That(resilience.EdgeConnectivity).IsEqualTo(2);
        await Assert.That(resilience.VertexConnectivity).IsEqualTo(2);
    }
}
