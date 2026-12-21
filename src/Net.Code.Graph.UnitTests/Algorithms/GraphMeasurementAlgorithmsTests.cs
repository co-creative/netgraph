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

    [Test]
    public async Task Directed_measurements_expose_degrees_eccentricity_and_diameter_for_record_struct_models()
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

        await Assert.That(measurements.OutDegree(v1)).IsEqualTo(2);
        await Assert.That(measurements.InDegree(v1)).IsEqualTo(0);
        await Assert.That(measurements.InDegree(v3)).IsEqualTo(2);
        await Assert.That(measurements.OutDegree(v5)).IsEqualTo(1);
        await Assert.That(measurements.Eccentricity(v1, edge => edge.Weight)).IsEqualTo(6d);
        await Assert.That(measurements.Eccentricity(v6, edge => edge.Weight)).IsEqualTo(double.PositiveInfinity); // v6 reaches nothing
        await Assert.That(measurements.Diameter(edge => edge.Weight)).IsEqualTo(double.PositiveInfinity);
    }

    [Test]
    public async Task Undirected_measurements_support_class_vertices_and_edges()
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

        await Assert.That(degrees[a]).IsEqualTo(1);
        await Assert.That(degrees[b]).IsEqualTo(2);
        await Assert.That(degrees[c]).IsEqualTo(2);
        await Assert.That(degrees[d]).IsEqualTo(1);
        await Assert.That(distanceMetrics.GetEccentricity(a)).IsEqualTo(3d);
        await Assert.That(distanceMetrics.Radius).IsEqualTo(2d);
        await Assert.That(distanceMetrics.Diameter).IsEqualTo(3d);
        await Assert.That(distanceMetrics.Centers.Select(vertex => vertex.Id).ToArray()).IsEquivalentTo(["B", "C"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task An_isolated_vertex_makes_every_eccentricity_infinite()
    {
        var graph = Graph.CreateUndirected<string>([("A", "B")]);
        graph.AddVertex("Z");

        var metrics = graph.DistanceMetrics(_ => 1d);

        foreach (var value in metrics.Eccentricities.Values)
        {
            await Assert.That(value).IsEqualTo(double.PositiveInfinity);
        }
        await Assert.That(metrics.Radius).IsEqualTo(double.PositiveInfinity);
        await Assert.That(metrics.Diameter).IsEqualTo(double.PositiveInfinity);
        await Assert.That(metrics.Centers).IsEquivalentTo(["A", "B", "Z"], CollectionOrdering.Matching);
        await Assert.That(graph.Eccentricity("Z", _ => 1d)).IsEqualTo(double.PositiveInfinity);
        await Assert.That(graph.Eccentricity("A", _ => 1d)).IsEqualTo(double.PositiveInfinity);
    }

    [Test]
    public async Task Two_components_give_infinite_radius_and_diameter()
    {
        var graph = Graph.CreateUndirected<string>([("A", "B"), ("C", "D")]);

        await Assert.That(graph.Radius(_ => 1d)).IsEqualTo(double.PositiveInfinity);
        await Assert.That(graph.Diameter(_ => 1d)).IsEqualTo(double.PositiveInfinity);
    }

    [Test]
    public async Task A_directed_graph_that_is_not_strongly_connected_has_infinite_eccentricity_where_a_vertex_is_unreachable()
    {
        // A and B reach each other and C; nothing leads back from C.
        var graph = Graph.CreateDirected<string>([("A", "B"), ("B", "A"), ("B", "C")]);

        var metrics = graph.DistanceMetrics(_ => 1d);

        await Assert.That(metrics.GetEccentricity("A")).IsEqualTo(2d);
        await Assert.That(metrics.GetEccentricity("B")).IsEqualTo(1d);
        await Assert.That(metrics.GetEccentricity("C")).IsEqualTo(double.PositiveInfinity);
        await Assert.That(metrics.Radius).IsEqualTo(1d);
        await Assert.That(metrics.Diameter).IsEqualTo(double.PositiveInfinity);
        await Assert.That(metrics.Centers).IsEquivalentTo(["B"], CollectionOrdering.Matching);
        await Assert.That(graph.Eccentricity("C", _ => 1d)).IsEqualTo(double.PositiveInfinity);
    }

    [Test]
    public async Task A_single_vertex_has_eccentricity_zero()
    {
        var graph = Graph.CreateUndirected<string>();
        graph.AddVertex("A");

        var metrics = graph.DistanceMetrics(_ => 1d);

        await Assert.That(metrics.GetEccentricity("A")).IsEqualTo(0d);
        await Assert.That(metrics.Radius).IsEqualTo(0d);
        await Assert.That(metrics.Diameter).IsEqualTo(0d);
        await Assert.That(metrics.Centers).IsEquivalentTo(["A"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Measurements_name_the_weight_parameter_like_the_shortest_path_methods()
    {
        var directed = Graph.CreateDirected<int>([(1, 2), (2, 1)]);
        var undirected = Graph.CreateUndirected<int>([(1, 2)]);

        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => directed.Diameter(weight: _ => -1d)).ParamName).IsEqualTo("weight");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => undirected.Diameter(weight: _ => -1d)).ParamName).IsEqualTo("weight");
        await Assert.That(Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => undirected.Eccentricity(1, weight: _ => double.NaN)).ParamName).IsEqualTo("weight");
    }
}
