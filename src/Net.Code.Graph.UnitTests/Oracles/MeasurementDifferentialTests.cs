using Net.Code.Graph.Algorithms.Measurements;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Degrees and distance measurements on the core must equal the frozen <see cref="LegacyMeasurements"/>, bit for bit
/// and in the same order, and the parallel searches must give exactly the sequential result.
/// </summary>
public sealed class MeasurementDifferentialTests
{
    public static TheoryData<int> SeedData() => DifferentialTests.SeedData();

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Int_vertices_agree_with_oracle(int seed) => AssertAgreement(seed, VertexKinds.Int);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void String_vertices_agree_with_oracle(int seed) => AssertAgreement(seed, VertexKinds.String);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Struct_vertices_agree_with_oracle(int seed) => AssertAgreement(seed, VertexKinds.Struct);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Class_vertices_with_comparer_agree_with_oracle(int seed) => AssertAgreement(seed, VertexKinds.Class);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Parallel_searches_on_larger_graphs_equal_the_oracle(int seed)
    {
        var shape = GraphShape.Sized(seed, vertexCount: 300, averageDegree: 3);
        var weight = (WEdge<int> e) => e.Weight / 7d;

        var directed = shape.ToDirected(VertexKinds.Int);
        AssertSame(LegacyMeasurements.DistanceMetrics(directed, weight), Run(Topology<int, WEdge<int>>.Of(directed), weight, parallel: true));

        var undirected = shape.ToUndirected(VertexKinds.Int);
        AssertSame(LegacyMeasurements.DistanceMetrics(undirected, weight), Run(Topology<int, WEdge<int>>.Of(undirected), weight, parallel: true));
    }

    [Fact]
    public void Parallel_searches_report_the_error_of_the_first_failing_source()
    {
        // Vertex 0 reaches only a NaN weight; vertex 2 reaches only a negative one. A sequential run fails at vertex 0.
        var graph = Graph.CreateDirected<int, WEdge<int>>();
        graph.AddEdge(new WEdge<int>(0, 1, -2));
        graph.AddEdge(new WEdge<int>(2, 3, -1));
        var weight = (WEdge<int> e) => e.Weight == -2 ? double.NaN : e.Weight;
        var topology = Topology<int, WEdge<int>>.Of(graph);

        var sequential = Assert.Throws<ArgumentOutOfRangeException>(() => Run(topology, weight, parallel: false));
        var parallel = Assert.Throws<ArgumentOutOfRangeException>(() => Run(topology, weight, parallel: true));

        Assert.Equal("weight", parallel.ParamName);
        Assert.Equal(sequential.Message, parallel.Message);
    }

    [Fact]
    public void A_canceled_token_stops_the_searches()
    {
        var graph = Graph.CreateUndirected<int>([(0, 1), (1, 2)]);
        var canceled = new CancellationToken(canceled: true);

        Assert.ThrowsAny<OperationCanceledException>(() => graph.DistanceMetrics(_ => 1d, canceled));
        Assert.ThrowsAny<OperationCanceledException>(() => graph.Radius(_ => 1d, canceled));
        Assert.ThrowsAny<OperationCanceledException>(() => graph.Diameter(_ => 1d, canceled));
        Assert.ThrowsAny<OperationCanceledException>(() => Run(Topology<int, Edge<int>>.Of(graph), _ => 1d, parallel: true, canceled));
    }

    private static DistanceMetricsResult<TVertex> Run<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        Func<TEdge, double> weight,
        bool parallel,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        GraphMeasurementExtensions.DistanceMetrics(topology, weight, cancellationToken, parallel);

    private static void AssertSame<TVertex>(
        (Dictionary<TVertex, double> Eccentricities, double Radius, double Diameter, TVertex[] Centers) expected,
        DistanceMetricsResult<TVertex> actual)
        where TVertex : notnull
    {
        Assert.Equal(expected.Eccentricities.ToArray(), actual.Eccentricities.ToArray());
        Assert.Equal(expected.Radius, actual.Radius);
        Assert.Equal(expected.Diameter, actual.Diameter);
        Assert.Equal(expected.Centers, actual.Centers);
    }

    private static void AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var shape = GraphShape.Create(seed);
        var directed = shape.ToDirected(kind);
        var undirected = shape.ToUndirected(kind);
        var absent = kind.Map(shape.VertexCount + 1, new Random(seed));

        foreach (var vertex in directed.Vertices.Append(absent))
        {
            Assert.Equal(LegacyMeasurements.OutDegree(directed, vertex), directed.OutDegree(vertex));
            Assert.Equal(LegacyMeasurements.InDegree(directed, vertex), directed.InDegree(vertex));
            Assert.Equal(LegacyMeasurements.Degree(undirected, vertex), undirected.Degree(vertex));
        }

        Assert.Equal(LegacyMeasurements.OutDegrees(directed).ToArray(), directed.OutDegrees().ToArray());
        Assert.Equal(LegacyMeasurements.InDegrees(directed).ToArray(), directed.InDegrees().ToArray());
        Assert.Equal(LegacyMeasurements.Degrees(undirected).ToArray(), undirected.Degrees().ToArray());

        // Sevenths make distances inexact in binary; one shape in ten has a negative or non-finite weight.
        Func<WEdge<TVertex>, double> weight = (seed % 10) switch
        {
            0 => e => e.Weight - 1,
            1 => e => e.Weight == 4 ? double.PositiveInfinity : e.Weight,
            _ => e => e.Weight / 7d,
        };

        foreach (var parallel in new[] { false, true })
        {
            Outcome.AssertSame(
                () => LegacyMeasurements.DistanceMetrics(directed, weight),
                () => Run(Topology<TVertex, WEdge<TVertex>>.Of(directed), weight, parallel),
                AssertSame);
            Outcome.AssertSame(
                () => LegacyMeasurements.DistanceMetrics(undirected, weight),
                () => Run(Topology<TVertex, WEdge<TVertex>>.Of(undirected), weight, parallel),
                AssertSame);
        }

        Outcome.AssertSame(() => LegacyMeasurements.Radius(directed, weight), () => directed.Radius(weight), Assert.Equal);
        Outcome.AssertSame(() => LegacyMeasurements.Diameter(undirected, weight), () => undirected.Diameter(weight), Assert.Equal);
        foreach (var source in directed.Vertices.Take(3))
        {
            Outcome.AssertSame(() => LegacyMeasurements.Eccentricity(directed, source, weight), () => directed.Eccentricity(source, weight), Assert.Equal);
            Outcome.AssertSame(() => LegacyMeasurements.Eccentricity(undirected, source, weight), () => undirected.Eccentricity(source, weight), Assert.Equal);
        }

        Outcome.AssertSame(() => LegacyMeasurements.Eccentricity(directed, absent, weight), () => directed.Eccentricity(absent, weight), Assert.Equal);
    }
}
