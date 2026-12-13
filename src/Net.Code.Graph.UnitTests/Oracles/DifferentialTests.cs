using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Traversal;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Randomized differential tests: the library must agree with the frozen <see cref="LegacyAlgorithms"/>
/// on visit orders, distances, chosen paths (tie-breaking included) and component order, for
/// int, string, record struct and class-with-comparer vertices.
/// </summary>
public sealed class DifferentialTests
{
    private const int Seeds = 150;

    public static TheoryData<int> SeedData()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < Seeds; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Int_vertices_agree_with_oracle(int seed) => AssertAgreement(GraphShape.Create(seed), VertexKinds.Int);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void String_vertices_agree_with_oracle(int seed) => AssertAgreement(GraphShape.Create(seed), VertexKinds.String);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Struct_vertices_agree_with_oracle(int seed) => AssertAgreement(GraphShape.Create(seed), VertexKinds.Struct);

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Class_vertices_with_comparer_agree_with_oracle(int seed) => AssertAgreement(GraphShape.Create(seed), VertexKinds.Class);

    private static DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> Build<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var random = new Random(shape.Seed);
        var graph = Graph.CreateDirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
        foreach (var id in shape.IsolatedFirst)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        foreach (var (source, target, weight) in shape.Edges)
        {
            graph.AddEdge(new WEdge<TVertex>(kind.Map(source, random), kind.Map(target, random), weight));
        }

        for (var id = 0; id < shape.VertexCount; id++)
        {
            graph.AddVertex(kind.Map(id, random));
        }

        return graph;
    }

    private static void AssertAgreement<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var graph = Build(shape, kind);
        var comparer = kind.Comparer;
        var vertices = graph.Vertices.ToArray();

        foreach (var start in vertices)
        {
            Assert.Equal(LegacyAlgorithms.BreadthFirst(graph, start, comparer), graph.BreadthFirst(start).VisitOrder, comparer);
            Assert.Equal(LegacyAlgorithms.DepthFirst(graph, start, comparer), graph.DepthFirst(start).VisitOrder, comparer);
        }

        foreach (var source in vertices.Take(4))
        {
            AssertDijkstraAgrees(graph, source, comparer, vertices);
            AssertBellmanFordAgrees(graph, source, comparer, vertices);
        }

        if (shape.VertexCount <= 12)
        {
            AssertAllPairsAgree(graph, comparer, vertices);
        }

        var (order, cycle) = LegacyAlgorithms.TopologicalSort(graph, comparer);
        var topological = graph.TopologicalSort();
        Assert.Equal(order, topological.Order, comparer);
        Assert.Equal(cycle, topological.CycleVertices, comparer);

        AssertComponents(LegacyAlgorithms.StronglyConnectedComponents(graph, comparer), graph.StronglyConnectedComponents().Components, comparer);
        AssertComponents(LegacyAlgorithms.WeaklyConnectedComponents(graph, comparer), graph.WeaklyConnectedComponents().Components, comparer);
    }

    private static void AssertDijkstraAgrees<TVertex>(
        DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph,
        TVertex source,
        IEqualityComparer<TVertex> comparer,
        TVertex[] vertices)
        where TVertex : notnull
    {
        var expected = LegacyAlgorithms.Dijkstra(graph, source, e => e.Weight, comparer);
        var actual = graph.Dijkstra(source, e => e.Weight);
        var unweighted = graph.ShortestPaths(source);
        var expectedHops = LegacyAlgorithms.Dijkstra(graph, source, _ => 1, comparer);

        foreach (var vertex in vertices)
        {
            var reached = expected.Distances.TryGetValue(vertex, out var distance);
            Assert.Equal(reached ? (int)distance : null, actual.DistanceTo(vertex));
            Assert.Equal(reached, actual.TryGetPath(vertex, out var path));
            Assert.Equal(reached, actual.IsReachable(vertex));
            if (!reached)
            {
                Assert.Null(graph.ShortestPath(source, vertex, e => e.Weight));
                Assert.Null(graph.ShortestPath(source, vertex));
                continue;
            }

            var expectedPath = expected.PathTo(vertex, comparer)!;
            Assert.Equal(expectedPath, path!, comparer);
            AssertWellFormed(path!, comparer, e => e.Weight);

            // Stopping at the target must give the same path as the full search.
            var direct = graph.ShortestPath(source, vertex, e => e.Weight);
            Assert.NotNull(direct);
            Assert.Equal(expectedPath, direct, comparer);
            Assert.Equal((int)distance, direct.Cost);

            // A* with a zero heuristic is Dijkstra with a goal.
            var astar = graph.AStar(source, vertex, e => e.Weight, _ => 0).PathTo(vertex);
            Assert.NotNull(astar);
            Assert.Equal(expectedPath, astar, comparer);

            // Unweighted paths are breadth-first paths, which the legacy Dijkstra reproduces with unit weights.
            var hops = graph.ShortestPath(source, vertex);
            Assert.NotNull(hops);
            Assert.Equal(expectedHops.PathTo(vertex, comparer)!, hops, comparer);
            Assert.Equal(hops.Edges.Count, hops.Cost);
            Assert.Equal(hops.Cost, unweighted.DistanceTo(vertex));
            AssertWellFormed(hops, comparer, _ => 1);
        }
    }

    private static void AssertWellFormed<TVertex>(
        GraphPath<TVertex, WEdge<TVertex>, int> path,
        IEqualityComparer<TVertex> comparer,
        Func<WEdge<TVertex>, int> weight)
        where TVertex : notnull
    {
        Assert.Equal(path.Count - 1, path.Edges.Count);
        var total = 0;
        for (var i = 0; i < path.Edges.Count; i++)
        {
            Assert.True(comparer.Equals(path[i], path.Edges[i].Source));
            Assert.True(comparer.Equals(path[i + 1], path.Edges[i].Target));
            total += weight(path.Edges[i]);
        }

        Assert.Equal(total, path.Cost);
    }

    private static void AssertBellmanFordAgrees<TVertex>(
        DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph,
        TVertex source,
        IEqualityComparer<TVertex> comparer,
        TVertex[] vertices)
        where TVertex : notnull
    {
        // Shift weights down so negative edges and negative cycles occur.
        var expected = LegacyAlgorithms.BellmanFord(graph, source, e => e.Weight - 1, comparer, out var negativeCycle);
        var actual = graph.BellmanFord(source, e => e.Weight - 1);

        Assert.Equal(negativeCycle.Count > 0, actual.HasNegativeCycle);
        Assert.True(negativeCycle.SetEquals(actual.NegativeCycleVertices));
        Assert.Equal(negativeCycle.Count, actual.NegativeCycleVertices.Count);
        if (actual.HasNegativeCycle)
        {
            return;
        }

        foreach (var vertex in vertices)
        {
            var reached = expected.Distances.TryGetValue(vertex, out var distance);
            Assert.Equal(reached ? (int)distance : null, actual.DistanceTo(vertex));
            Assert.Equal(reached, actual.TryGetPath(vertex, out var path));
            if (reached)
            {
                Assert.Equal(expected.PathTo(vertex, comparer)!, path!, comparer);
                AssertWellFormed(path!, comparer, e => e.Weight - 1);
            }
        }
    }

    private static void AssertAllPairsAgree<TVertex>(
        DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph,
        IEqualityComparer<TVertex> comparer,
        TVertex[] vertices)
        where TVertex : notnull
    {
        var floyd = graph.FloydWarshall(e => e.Weight);
        var johnson = graph.Johnson(e => e.Weight);
        Assert.False(floyd.HasNegativeCycle);
        foreach (var source in vertices)
        {
            var expected = LegacyAlgorithms.Dijkstra(graph, source, e => e.Weight, comparer);
            foreach (var target in vertices)
            {
                var reached = expected.Distances.TryGetValue(target, out var distance);
                int? want = reached ? (int)distance : null;
                Assert.Equal(want, floyd.DistanceBetween(source, target));
                Assert.Equal(want, johnson.DistanceBetween(source, target));
                foreach (var path in new[] { floyd.PathBetween(source, target), johnson.PathBetween(source, target) })
                {
                    Assert.Equal(reached, path is not null);
                    if (path is not null)
                    {
                        Assert.True(comparer.Equals(source, path[0]));
                        Assert.True(comparer.Equals(target, path[^1]));
                    }
                }
            }
        }
    }

    private static void AssertComponents<TVertex>(
        List<List<TVertex>> expected,
        IReadOnlyList<IReadOnlyList<TVertex>> actual,
        IEqualityComparer<TVertex> comparer)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(expected[i], actual[i], comparer);
        }
    }
}
