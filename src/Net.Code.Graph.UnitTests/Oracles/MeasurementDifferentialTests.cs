using Net.Code.Graph.Algorithms.Measurements;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Degrees and distance measurements on the core must equal the frozen <see cref="LegacyMeasurements"/>, bit for bit
/// and in the same order, and the parallel searches must give exactly the sequential result.
/// </summary>
public sealed class MeasurementDifferentialTests
{
    public static List<int> SeedData() => DifferentialTests.SeedData();

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Int_vertices_agree_with_oracle(int seed) => await AssertAgreement(seed, VertexKinds.Int);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task String_vertices_agree_with_oracle(int seed) => await AssertAgreement(seed, VertexKinds.String);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Struct_vertices_agree_with_oracle(int seed) => await AssertAgreement(seed, VertexKinds.Struct);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Class_vertices_with_comparer_agree_with_oracle(int seed) => await AssertAgreement(seed, VertexKinds.Class);

    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task Parallel_searches_on_larger_graphs_equal_the_oracle(int seed)
    {
        var shape = GraphShape.Sized(seed, vertexCount: 300, averageDegree: 3);
        var weight = (WEdge<int> e) => e.Weight / 7d;

        var directed = shape.ToDirected(VertexKinds.Int);
        await AssertSame(LegacyMeasurements.DistanceMetrics(directed, weight), Run(Topology<int, WEdge<int>>.Of(directed), weight, parallel: true));

        var undirected = shape.ToUndirected(VertexKinds.Int);
        await AssertSame(LegacyMeasurements.DistanceMetrics(undirected, weight), Run(Topology<int, WEdge<int>>.Of(undirected), weight, parallel: true));
    }

    [Test]
    public async Task Parallel_searches_report_the_error_of_the_first_failing_source()
    {
        // Vertex 0 reaches only a NaN weight; vertex 2 reaches only a negative one. A sequential run fails at vertex 0.
        var graph = Graph.CreateDirected<int, WEdge<int>>();
        graph.AddEdge(new WEdge<int>(0, 1, -2));
        graph.AddEdge(new WEdge<int>(2, 3, -1));
        var weight = (WEdge<int> e) => e.Weight == -2 ? double.NaN : e.Weight;
        var topology = Topology<int, WEdge<int>>.Of(graph);

        var sequential = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Run(topology, weight, parallel: false));
        var parallel = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Run(topology, weight, parallel: true));

        await Assert.That(parallel.ParamName).IsEqualTo("weight");
        await Assert.That(parallel.Message).IsEqualTo(sequential.Message);
    }

    [Test]
    public async Task A_canceled_token_stops_the_searches()
    {
        var graph = Graph.CreateUndirected<int>([(0, 1), (1, 2)]);
        var canceled = new CancellationToken(canceled: true);

        await Assert.That(() => graph.DistanceMetrics(_ => 1d, canceled)).Throws<OperationCanceledException>();
        await Assert.That(() => graph.Radius(_ => 1d, canceled)).Throws<OperationCanceledException>();
        await Assert.That(() => graph.Diameter(_ => 1d, canceled)).Throws<OperationCanceledException>();
        await Assert.That(() => Run(Topology<int, Edge<int>>.Of(graph), _ => 1d, parallel: true, canceled)).Throws<OperationCanceledException>();
    }

    private static DistanceMetricsResult<TVertex> Run<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        Func<TEdge, double> weight,
        bool parallel,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        GraphMeasurementExtensions.DistanceMetrics(topology, weight, cancellationToken, parallel);

    private static async Task AssertSame<TVertex>(
        (Dictionary<TVertex, double> Eccentricities, double Radius, double Diameter, TVertex[] Centers) expected,
        DistanceMetricsResult<TVertex> actual)
        where TVertex : notnull
    {
        await Assert.That(actual.Eccentricities.ToArray()).IsEquivalentTo(expected.Eccentricities.ToArray(), CollectionOrdering.Matching);
        await Assert.That(actual.Radius).IsEqualTo(expected.Radius);
        await Assert.That(actual.Diameter).IsEqualTo(expected.Diameter);
        await Assert.That(actual.Centers).IsEquivalentTo(expected.Centers, CollectionOrdering.Matching);
    }

    private static async Task AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var shape = GraphShape.Create(seed);
        var directed = shape.ToDirected(kind);
        var undirected = shape.ToUndirected(kind);
        var absent = kind.Map(shape.VertexCount + 1, new Random(seed));

        foreach (var vertex in directed.Vertices.Append(absent))
        {
            await Assert.That(directed.OutDegree(vertex)).IsEqualTo(LegacyMeasurements.OutDegree(directed, vertex));
            await Assert.That(directed.InDegree(vertex)).IsEqualTo(LegacyMeasurements.InDegree(directed, vertex));
            await Assert.That(undirected.Degree(vertex)).IsEqualTo(LegacyMeasurements.Degree(undirected, vertex));
        }

        await Assert.That(directed.OutDegrees().ToArray()).IsEquivalentTo(LegacyMeasurements.OutDegrees(directed).ToArray(), CollectionOrdering.Matching);
        await Assert.That(directed.InDegrees().ToArray()).IsEquivalentTo(LegacyMeasurements.InDegrees(directed).ToArray(), CollectionOrdering.Matching);
        await Assert.That(undirected.Degrees().ToArray()).IsEquivalentTo(LegacyMeasurements.Degrees(undirected).ToArray(), CollectionOrdering.Matching);

        // Sevenths make distances inexact in binary; one shape in ten has a negative or non-finite weight.
        Func<WEdge<TVertex>, double> weight = (seed % 10) switch
        {
            0 => e => e.Weight - 1,
            1 => e => e.Weight == 4 ? double.PositiveInfinity : e.Weight,
            _ => e => e.Weight / 7d,
        };

        foreach (var parallel in new[] { false, true })
        {
            await Outcome.AssertSame(
                () => LegacyMeasurements.DistanceMetrics(directed, weight),
                () => Run(Topology<TVertex, WEdge<TVertex>>.Of(directed), weight, parallel),
                AssertSame);
            await Outcome.AssertSame(
                () => LegacyMeasurements.DistanceMetrics(undirected, weight),
                () => Run(Topology<TVertex, WEdge<TVertex>>.Of(undirected), weight, parallel),
                AssertSame);
        }

        await Outcome.AssertSame(() => LegacyMeasurements.Radius(directed, weight), () => directed.Radius(weight), Outcome.Equal);
        await Outcome.AssertSame(() => LegacyMeasurements.Diameter(undirected, weight), () => undirected.Diameter(weight), Outcome.Equal);
        foreach (var source in directed.Vertices.Take(3))
        {
            await Outcome.AssertSame(() => LegacyMeasurements.Eccentricity(directed, source, weight), () => directed.Eccentricity(source, weight), Outcome.Equal);
            await Outcome.AssertSame(() => LegacyMeasurements.Eccentricity(undirected, source, weight), () => undirected.Eccentricity(source, weight), Outcome.Equal);
        }

        await Outcome.AssertSame(() => LegacyMeasurements.Eccentricity(directed, absent, weight), () => directed.Eccentricity(absent, weight), Outcome.Equal);
    }
}
