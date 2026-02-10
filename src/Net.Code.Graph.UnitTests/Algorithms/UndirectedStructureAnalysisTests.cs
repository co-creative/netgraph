using Net.Code.Graph.Abstractions;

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

    [Fact]
    public void Articulation_points_and_bridges_return_expected_values_for_record_struct_models()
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

        Assert.Equal([v2, v3, v5], structure.ArticulationPoints());
        Assert.Equal([e1, e2, e3, e4, e5], structure.Bridges());
    }

    [Fact]
    public void Articulation_points_and_bridges_support_class_vertices_and_edges()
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

        Assert.Equal(["C"], articulationPoints.Select(vertex => vertex.Id).ToArray());
        Assert.Equal(["C-D"], bridges.Select(edge => $"{edge.Source.Id}-{edge.Target.Id}").ToArray());
    }
}
