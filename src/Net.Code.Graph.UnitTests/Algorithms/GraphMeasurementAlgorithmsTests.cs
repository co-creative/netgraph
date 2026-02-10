using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class GraphMeasurementAlgorithmsTests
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

    [Fact]
    public void Directed_measurements_expose_degrees_eccentricity_and_diameter_for_record_struct_models()
    {
        var v1 = new VertexId(1);
        var v2 = new VertexId(2);
        var v3 = new VertexId(3);
        var v4 = new VertexId(4);
        var v5 = new VertexId(5);
        var v6 = new VertexId(6);

        var graph = Graph.CreateDirected<VertexId, WeightedStructEdge>(
        [
            new(v1, v2, 2),
            new(v1, v3, 6),
            new(v2, v3, 2),
            new(v2, v4, 2),
            new(v3, v4, 2),
            new(v4, v5, 1),
            new(v5, v6, 1)
        ]);

        var measurements = graph.Algorithms().Measurements();

        Assert.Equal(2, measurements.OutDegree(v1));
        Assert.Equal(0, measurements.InDegree(v1));
        Assert.Equal(2, measurements.InDegree(v3));
        Assert.Equal(1, measurements.OutDegree(v5));
        Assert.Equal(6d, measurements.Eccentricity(v1, edge => edge.Weight));
        Assert.Equal(6d, measurements.Diameter(edge => edge.Weight));
    }

    [Fact]
    public void Undirected_measurements_support_class_vertices_and_edges()
    {
        var a = new VertexNode("A");
        var b = new VertexNode("B");
        var c = new VertexNode("C");
        var d = new VertexNode("D");

        var graph = Graph.CreateUndirected<VertexNode, WeightedNodeEdge>(
        [
            new(a, b, 1),
            new(b, c, 1),
            new(c, d, 1)
        ]);

        var measurements = graph.Algorithms().Measurements();
        var degrees = measurements.Degrees();
        var distanceMetrics = measurements.DistanceMetrics(edge => edge.Weight);

        Assert.Equal(1, degrees[a]);
        Assert.Equal(2, degrees[b]);
        Assert.Equal(2, degrees[c]);
        Assert.Equal(1, degrees[d]);
        Assert.Equal(3d, distanceMetrics.GetEccentricity(a));
        Assert.Equal(2d, distanceMetrics.Radius);
        Assert.Equal(3d, distanceMetrics.Diameter);
        Assert.Equal(["B", "C"], distanceMetrics.Centers.Select(vertex => vertex.Id).ToArray());
    }
}
