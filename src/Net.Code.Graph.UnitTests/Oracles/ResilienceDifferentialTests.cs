namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Edge and vertex connectivity on the core must equal the all-pairs maximum-flow results of the frozen
/// <see cref="LegacyResilience"/>, on connected and disconnected multigraphs.
/// </summary>
public sealed class ResilienceDifferentialTests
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
    public async Task The_shapes_cover_vertex_connectivity_below_edge_connectivity()
    {
        var results = Enumerable.Range(0, 150)
            .Select(seed => GraphShape.Connected(seed, maxVertices: 8).ToUndirected(VertexKinds.Int).ConnectivityResilience())
            .ToList();

        await Assert.That(results).Contains(result => result.VertexConnectivity < result.EdgeConnectivity);
        await Assert.That(results).Contains(result => result.VertexConnectivity >= 2);
    }

    [Test]
    public async Task A_canceled_token_stops_the_computation()
    {
        var graph = Graph.CreateUndirected<int>([(0, 1), (1, 2), (2, 0)]);

        var canceled = new CancellationToken(canceled: true);

        await Assert.That(() => graph.ConnectivityResilience(canceled)).Throws<OperationCanceledException>();
        await Assert.That(() => graph.EdgeConnectivity(canceled)).Throws<OperationCanceledException>();
        await Assert.That(() => graph.VertexConnectivity(canceled)).Throws<OperationCanceledException>();
    }

    private static async Task AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        await Check(GraphShape.Connected(seed).ToUndirected(kind));
        await Check(GraphShape.Connected(seed, maxVertices: 6).ToUndirected(kind));
        await Check(GraphShape.Create(seed, maxVertices: 10).ToUndirected(kind));

        static async Task Check(UndirectedGraph<TVertex, WEdge<TVertex>> graph)
        {
            var expected = LegacyResilience.ConnectivityResilience(graph);
            var actual = graph.ConnectivityResilience();
            await Assert.That((actual.IsConnected, actual.EdgeConnectivity, actual.VertexConnectivity)).IsEqualTo(expected);
        }
    }
}
