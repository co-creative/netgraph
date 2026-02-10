using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Structure;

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

    [Fact]
    public void Eulerian_traversal_detects_and_constructs_circuit_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);

        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(v1, v2),
            new(v2, v3),
            new(v3, v1)
        ]);

        var result = graph.Algorithms().Structure().EulerianTraversal();

        Assert.True(result.HasEulerianPath);
        Assert.True(result.HasEulerianCircuit);
        Assert.Equal(3, result.EdgePath.Count);
        Assert.Equal(4, result.VertexPath.Count);
        Assert.Equal(result.VertexPath[0], result.VertexPath[^1]);
    }

    [Fact]
    public void Eulerian_traversal_detects_path_when_exactly_two_odd_vertices_exist()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);

        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(v1, v2),
            new(v2, v3),
            new(v3, v4)
        ]);

        var result = graph.EulerianTraversal();

        Assert.True(result.HasEulerianPath);
        Assert.False(result.HasEulerianCircuit);
        Assert.Equal([v1, v2, v3, v4], result.VertexPath);
    }

    [Fact]
    public void Eulerian_traversal_reports_no_path_when_graph_has_more_than_two_odd_vertices()
    {
        var graph = Graph.CreateUndirected<VertexId, StructEdge>(
        [
            new(new VertexId(1), new VertexId(2)),
            new(new VertexId(1), new VertexId(3)),
            new(new VertexId(1), new VertexId(4))
        ]);

        var result = graph.EulerianTraversal();

        Assert.False(result.HasEulerianPath);
        Assert.False(result.HasEulerianCircuit);
        Assert.Empty(result.EdgePath);
        Assert.Empty(result.VertexPath);
    }

    [Fact]
    public void Eulerian_traversal_supports_class_vertices_and_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");

        var graph = Graph.CreateUndirected<VertexNode, NodeEdge>(
        [
            new(a, b),
            new(b, c)
        ]);

        var result = graph.Algorithms().Structure().EulerianTraversal();

        Assert.True(result.HasEulerianPath);
        Assert.False(result.HasEulerianCircuit);
        Assert.Equal(["A", "B", "C"], result.VertexPath.Select(vertex => vertex.Id).ToArray());
    }
}
