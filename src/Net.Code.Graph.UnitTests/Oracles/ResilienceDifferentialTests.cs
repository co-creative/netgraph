namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Edge and vertex connectivity on the core must equal the all-pairs maximum-flow results of the frozen
/// <see cref="LegacyResilience"/>, on connected and disconnected multigraphs.
/// </summary>
public sealed class ResilienceDifferentialTests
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

    [Fact]
    public void The_shapes_cover_vertex_connectivity_below_edge_connectivity()
    {
        var results = Enumerable.Range(0, 150)
            .Select(seed => GraphShape.Connected(seed, maxVertices: 8).ToUndirected(VertexKinds.Int).ConnectivityResilience())
            .ToList();

        Assert.Contains(results, result => result.VertexConnectivity < result.EdgeConnectivity);
        Assert.Contains(results, result => result.VertexConnectivity >= 2);
    }

    [Fact]
    public void A_canceled_token_stops_the_computation()
    {
        var graph = Graph.CreateUndirected<int>([(0, 1), (1, 2), (2, 0)]);

        var canceled = new CancellationToken(canceled: true);

        Assert.ThrowsAny<OperationCanceledException>(() => graph.ConnectivityResilience(canceled));
        Assert.ThrowsAny<OperationCanceledException>(() => graph.EdgeConnectivity(canceled));
        Assert.ThrowsAny<OperationCanceledException>(() => graph.VertexConnectivity(canceled));
    }

    private static void AssertAgreement<TVertex>(int seed, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        Check(GraphShape.Connected(seed).ToUndirected(kind));
        Check(GraphShape.Connected(seed, maxVertices: 6).ToUndirected(kind));
        Check(GraphShape.Create(seed, maxVertices: 10).ToUndirected(kind));

        static void Check(UndirectedGraph<TVertex, WEdge<TVertex>> graph)
        {
            var expected = LegacyResilience.ConnectivityResilience(graph);
            var actual = graph.ConnectivityResilience();
            Assert.Equal(expected, (actual.IsConnected, actual.EdgeConnectivity, actual.VertexConnectivity));
        }
    }
}
