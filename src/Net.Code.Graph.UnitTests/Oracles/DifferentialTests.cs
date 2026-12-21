using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Traversal;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Randomized differential tests: the library must agree with the frozen <see cref="LegacyAlgorithms"/>
/// on visit orders, distances, chosen paths (tie-breaking included) and component order, for
/// int, string, record struct and class-with-comparer vertices.
/// </summary>
public sealed class DifferentialTests
{
    private const int Seeds = 150;

    public static List<int> SeedData()
    {
        var data = new List<int>();
        for (var seed = 0; seed < Seeds; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Int_vertices_agree_with_oracle(int seed) => await AssertAgreement(GraphShape.Create(seed), VertexKinds.Int);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task String_vertices_agree_with_oracle(int seed) => await AssertAgreement(GraphShape.Create(seed), VertexKinds.String);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Struct_vertices_agree_with_oracle(int seed) => await AssertAgreement(GraphShape.Create(seed), VertexKinds.Struct);

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Class_vertices_with_comparer_agree_with_oracle(int seed) => await AssertAgreement(GraphShape.Create(seed), VertexKinds.Class);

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

    private static async Task AssertAgreement<TVertex>(GraphShape shape, VertexKind<TVertex> kind)
        where TVertex : notnull
    {
        var graph = Build(shape, kind);
        var comparer = kind.Comparer;
        var vertices = graph.Vertices.ToArray();

        foreach (var start in vertices)
        {
            await Assert.That(graph.BreadthFirst(start).VisitOrder).IsEquivalentTo(LegacyAlgorithms.BreadthFirst(graph, start, comparer), comparer, CollectionOrdering.Matching);
            await Assert.That(graph.DepthFirst(start).VisitOrder).IsEquivalentTo(LegacyAlgorithms.DepthFirst(graph, start, comparer), comparer, CollectionOrdering.Matching);
        }

        foreach (var source in vertices.Take(4))
        {
            await AssertDijkstraAgrees(graph, source, comparer, vertices);
            await AssertBellmanFordAgrees(graph, source, comparer, vertices);
        }

        if (shape.VertexCount <= 12)
        {
            await AssertAllPairsAgree(graph, comparer, vertices);
        }

        var (order, cycle) = LegacyAlgorithms.TopologicalSort(graph, comparer);
        var topological = graph.TopologicalSort();
        await Assert.That(topological.Order).IsEquivalentTo(order, comparer, CollectionOrdering.Matching);
        await Assert.That(topological.CycleVertices).IsEquivalentTo(cycle, comparer, CollectionOrdering.Matching);

        await AssertComponents(LegacyAlgorithms.StronglyConnectedComponents(graph, comparer), graph.StronglyConnectedComponents().Components, comparer);
        await AssertComponents(LegacyAlgorithms.WeaklyConnectedComponents(graph, comparer), graph.WeaklyConnectedComponents().Components, comparer);
    }

    private static async Task AssertDijkstraAgrees<TVertex>(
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
            await Assert.That(actual.DistanceTo(vertex)).IsEqualTo(reached ? (int)distance : null);
            await Assert.That(actual.TryGetPath(vertex, out var path)).IsEqualTo(reached);
            await Assert.That(actual.IsReachable(vertex)).IsEqualTo(reached);
            if (!reached)
            {
                await Assert.That(graph.ShortestPath(source, vertex, e => e.Weight)).IsNull();
                await Assert.That(graph.ShortestPath(source, vertex)).IsNull();
                continue;
            }

            var expectedPath = expected.PathTo(vertex, comparer)!;
            await Assert.That(path!).IsEquivalentTo(expectedPath, comparer, CollectionOrdering.Matching);
            await AssertWellFormed(path!, comparer, e => e.Weight);

            // Stopping at the target must give the same path as the full search.
            var direct = graph.ShortestPath(source, vertex, e => e.Weight);
            await Assert.That(direct).IsNotNull();
            await Assert.That(direct).IsEquivalentTo(expectedPath, comparer, CollectionOrdering.Matching);
            await Assert.That(direct.Cost).IsEqualTo((int)distance);

            // A* with a zero heuristic is Dijkstra with a goal.
            var astar = graph.AStar(source, vertex, e => e.Weight, _ => 0).PathTo(vertex);
            await Assert.That(astar).IsNotNull();
            await Assert.That(astar).IsEquivalentTo(expectedPath, comparer, CollectionOrdering.Matching);

            // Unweighted paths are breadth-first paths, which the legacy Dijkstra reproduces with unit weights.
            var hops = graph.ShortestPath(source, vertex);
            await Assert.That(hops).IsNotNull();
            await Assert.That(hops).IsEquivalentTo(expectedHops.PathTo(vertex, comparer)!, comparer, CollectionOrdering.Matching);
            await Assert.That(hops.Cost).IsEqualTo(hops.Edges.Count);
            await Assert.That(unweighted.DistanceTo(vertex)).IsEqualTo(hops.Cost);
            await AssertWellFormed(hops, comparer, _ => 1);
        }
    }

    private static async Task AssertWellFormed<TVertex>(
        GraphPath<TVertex, WEdge<TVertex>, int> path,
        IEqualityComparer<TVertex> comparer,
        Func<WEdge<TVertex>, int> weight)
        where TVertex : notnull
    {
        await Assert.That(path.Edges.Count).IsEqualTo(path.Count - 1);
        var total = 0;
        for (var i = 0; i < path.Edges.Count; i++)
        {
            await Assert.That(comparer.Equals(path[i], path.Edges[i].Source)).IsTrue();
            await Assert.That(comparer.Equals(path[i + 1], path.Edges[i].Target)).IsTrue();
            total += weight(path.Edges[i]);
        }

        await Assert.That(path.Cost).IsEqualTo(total);
    }

    private static async Task AssertBellmanFordAgrees<TVertex>(
        DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph,
        TVertex source,
        IEqualityComparer<TVertex> comparer,
        TVertex[] vertices)
        where TVertex : notnull
    {
        // Shift weights down so negative edges and negative cycles occur.
        var expected = LegacyAlgorithms.BellmanFord(graph, source, e => e.Weight - 1, comparer, out var negativeCycle);
        var actual = graph.BellmanFord(source, e => e.Weight - 1);

        await Assert.That(actual.HasNegativeCycle).IsEqualTo(negativeCycle.Count > 0);
        await Assert.That(negativeCycle.SetEquals(actual.NegativeCycleVertices)).IsTrue();
        await Assert.That(actual.NegativeCycleVertices.Count).IsEqualTo(negativeCycle.Count);
        if (actual.HasNegativeCycle)
        {
            return;
        }

        foreach (var vertex in vertices)
        {
            var reached = expected.Distances.TryGetValue(vertex, out var distance);
            await Assert.That(actual.DistanceTo(vertex)).IsEqualTo(reached ? (int)distance : null);
            await Assert.That(actual.TryGetPath(vertex, out var path)).IsEqualTo(reached);
            if (reached)
            {
                await Assert.That(path!).IsEquivalentTo(expected.PathTo(vertex, comparer)!, comparer, CollectionOrdering.Matching);
                await AssertWellFormed(path!, comparer, e => e.Weight - 1);
            }
        }
    }

    private static async Task AssertAllPairsAgree<TVertex>(
        DirectedAdjacencyGraph<TVertex, WEdge<TVertex>> graph,
        IEqualityComparer<TVertex> comparer,
        TVertex[] vertices)
        where TVertex : notnull
    {
        var floyd = graph.FloydWarshall(e => e.Weight);
        var johnson = graph.Johnson(e => e.Weight);
        await Assert.That(floyd.HasNegativeCycle).IsFalse();
        foreach (var source in vertices)
        {
            var expected = LegacyAlgorithms.Dijkstra(graph, source, e => e.Weight, comparer);
            foreach (var target in vertices)
            {
                var reached = expected.Distances.TryGetValue(target, out var distance);
                int? want = reached ? (int)distance : null;
                await Assert.That(floyd.DistanceBetween(source, target)).IsEqualTo(want);
                await Assert.That(johnson.DistanceBetween(source, target)).IsEqualTo(want);
                foreach (var path in new[] { floyd.PathBetween(source, target), johnson.PathBetween(source, target) })
                {
                    await Assert.That(path is not null).IsEqualTo(reached);
                    if (path is not null)
                    {
                        await Assert.That(comparer.Equals(source, path[0])).IsTrue();
                        await Assert.That(comparer.Equals(target, path[^1])).IsTrue();
                    }
                }
            }
        }
    }

    private static async Task AssertComponents<TVertex>(
        List<List<TVertex>> expected,
        IReadOnlyList<IReadOnlyList<TVertex>> actual,
        IEqualityComparer<TVertex> comparer)
    {
        await Assert.That(actual.Count).IsEqualTo(expected.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            await Assert.That(actual[i]).IsEquivalentTo(expected[i], comparer, CollectionOrdering.Matching);
        }
    }
}
