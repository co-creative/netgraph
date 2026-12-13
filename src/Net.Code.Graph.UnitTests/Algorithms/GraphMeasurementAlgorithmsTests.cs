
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
        Assert.Equal(double.PositiveInfinity, measurements.Eccentricity(v6, edge => edge.Weight)); // v6 reaches nothing
        Assert.Equal(double.PositiveInfinity, measurements.Diameter(edge => edge.Weight));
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

    [Fact]
    public void An_isolated_vertex_makes_every_eccentricity_infinite()
    {
        var graph = Graph.CreateUndirected<string>([("A", "B")]);
        graph.AddVertex("Z");

        var metrics = graph.DistanceMetrics(_ => 1d);

        Assert.All(metrics.Eccentricities.Values, value => Assert.Equal(double.PositiveInfinity, value));
        Assert.Equal(double.PositiveInfinity, metrics.Radius);
        Assert.Equal(double.PositiveInfinity, metrics.Diameter);
        Assert.Equal(["A", "B", "Z"], metrics.Centers);
        Assert.Equal(double.PositiveInfinity, graph.Eccentricity("Z", _ => 1d));
        Assert.Equal(double.PositiveInfinity, graph.Eccentricity("A", _ => 1d));
    }

    [Fact]
    public void Two_components_give_infinite_radius_and_diameter()
    {
        var graph = Graph.CreateUndirected<string>([("A", "B"), ("C", "D")]);

        Assert.Equal(double.PositiveInfinity, graph.Radius(_ => 1d));
        Assert.Equal(double.PositiveInfinity, graph.Diameter(_ => 1d));
    }

    [Fact]
    public void A_directed_graph_that_is_not_strongly_connected_has_infinite_eccentricity_where_a_vertex_is_unreachable()
    {
        // A and B reach each other and C; nothing leads back from C.
        var graph = Graph.CreateDirected<string>([("A", "B"), ("B", "A"), ("B", "C")]);

        var metrics = graph.DistanceMetrics(_ => 1d);

        Assert.Equal(2d, metrics.GetEccentricity("A"));
        Assert.Equal(1d, metrics.GetEccentricity("B"));
        Assert.Equal(double.PositiveInfinity, metrics.GetEccentricity("C"));
        Assert.Equal(1d, metrics.Radius);
        Assert.Equal(double.PositiveInfinity, metrics.Diameter);
        Assert.Equal(["B"], metrics.Centers);
        Assert.Equal(double.PositiveInfinity, graph.Eccentricity("C", _ => 1d));
    }

    [Fact]
    public void A_single_vertex_has_eccentricity_zero()
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertex("A");

        var metrics = graph.DistanceMetrics(_ => 1d);

        Assert.Equal(0d, metrics.GetEccentricity("A"));
        Assert.Equal(0d, metrics.Radius);
        Assert.Equal(0d, metrics.Diameter);
        Assert.Equal(["A"], metrics.Centers);
    }

    [Fact]
    public void Measurements_name_the_weight_parameter_like_the_shortest_path_methods()
    {
        var directed = Graph.CreateDirected<int>([(1, 2), (2, 1)]);
        var undirected = Graph.CreateUndirected<int>([(1, 2)]);

        Assert.Equal("weight", Assert.Throws<ArgumentOutOfRangeException>(() => directed.Diameter(weight: _ => -1d)).ParamName);
        Assert.Equal("weight", Assert.Throws<ArgumentOutOfRangeException>(() => undirected.Diameter(weight: _ => -1d)).ParamName);
        Assert.Equal("weight", Assert.Throws<ArgumentOutOfRangeException>(() => undirected.Eccentricity(1, weight: _ => double.NaN)).ParamName);
    }
}
