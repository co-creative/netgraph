using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Randomized differential tests for bidirectional Dijkstra (against one-sided Dijkstra) and Yen's k shortest
/// paths (against a brute-force enumeration of every simple path), on directed and undirected multigraphs with
/// parallel edges, self-loops, zero weights and unreachable vertices.
/// </summary>
public sealed class AlternativePathDifferentialTests
{
    private const int BidirectionalSeeds = 300;
    private const int YenSeeds = 200;

    public static List<int> BidirectionalSeedData() => Seeds(BidirectionalSeeds);

    public static List<int> YenSeedData() => Seeds(YenSeeds);

    [Test]
    [MethodDataSource(nameof(BidirectionalSeedData))]
    public async Task Bidirectional_directed_int_weights_match_dijkstra(int seed)
    {
        var shape = GraphShape.Create(seed);
        var graph = BuildDirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var expected = graph.ShortestPath(source, target, e => e.Weight);
            var actual = graph.BidirectionalShortestPath(source, target, e => e.Weight);
            await AssertSameCost(expected, actual, source, target, e => e.Weight, directed: true);
        }
    }

    [Test]
    [MethodDataSource(nameof(BidirectionalSeedData))]
    public async Task Bidirectional_undirected_int_weights_match_dijkstra(int seed)
    {
        var shape = GraphShape.Create(seed);
        var graph = BuildUndirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var expected = graph.ShortestPath(source, target, e => e.Weight);
            var actual = graph.BidirectionalShortestPath(source, target, e => e.Weight);
            await AssertSameCost(expected, actual, source, target, e => e.Weight, directed: false);
        }
    }

    [Test]
    [MethodDataSource(nameof(BidirectionalSeedData))]
    public async Task Bidirectional_double_weights_match_dijkstra(int seed)
    {
        // Halves are exact in binary, so sums in any order are equal and costs can be compared exactly.
        var shape = GraphShape.Create(seed, maxWeight: 7);
        var directed = BuildDirected(shape);
        var undirected = BuildUndirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            await AssertSameCost(
                directed.ShortestPath(source, target, e => e.Weight * 0.5),
                directed.BidirectionalShortestPath(source, target, e => e.Weight * 0.5),
                source,
                target,
                e => e.Weight * 0.5,
                directed: true);
            await AssertSameCost(
                undirected.ShortestPath(source, target, e => e.Weight * 0.5),
                undirected.BidirectionalShortestPath(source, target, e => e.Weight * 0.5),
                source,
                target,
                e => e.Weight * 0.5,
                directed: false);
        }
    }

    [Test]
    [MethodDataSource(nameof(YenSeedData))]
    public async Task Yen_directed_matches_brute_force(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 6, maxWeight: 3);
        var graph = BuildDirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var all = SimplePathCosts(source, target, v => graph.OutEdges(v).Select(e => (e, e.Target)));
            await AssertYen(all, source, target, true, k => graph.KShortestPaths(source, target, k, e => e.Weight));
            await AssertYen(all.Count, source, target, k => graph.KShortestPaths(source, target, k));
        }
    }

    [Test]
    [MethodDataSource(nameof(YenSeedData))]
    public async Task Yen_undirected_matches_brute_force(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 6, maxWeight: 3);
        var graph = BuildUndirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var all = SimplePathCosts(source, target, v => graph.AdjacentEdges(v).Select(e => (e, e.Source == v ? e.Target : e.Source)));
            await AssertYen(all, source, target, false, k => graph.KShortestPaths(source, target, k, e => e.Weight));
            await AssertYen(all.Count, source, target, k => graph.KShortestPaths(source, target, k));
        }
    }

    [Test]
    [MethodDataSource(nameof(YenSeedData))]
    public async Task Yen_first_path_is_the_shortest_path(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 10);
        var graph = BuildDirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var expected = graph.ShortestPath(source, target, e => e.Weight);
            var paths = graph.KShortestPaths(source, target, 1, e => e.Weight);
            if (expected is null)
            {
                await Assert.That(paths).IsEmpty();
                continue;
            }

            var path = await Assert.That(paths).HasSingleItem();
            await Assert.That(path.Vertices).IsEquivalentTo(expected.Vertices, CollectionOrdering.Matching);
            await Assert.That(expected.Edges.Select(e => (object)e).SequenceEqual(path.Edges.Select(e => (object)e), ReferenceEqualityComparer.Instance)).IsTrue();
        }
    }

    private static List<int> Seeds(int count)
    {
        var data = new List<int>();
        for (var seed = 0; seed < count; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    private static IEnumerable<(int Source, int Target)> Pairs(GraphShape shape)
    {
        for (var source = 0; source < Math.Min(shape.VertexCount, 4); source++)
        {
            for (var target = 0; target < shape.VertexCount; target++)
            {
                yield return (source, target);
            }
        }
    }

    private static DirectedAdjacencyGraph<int, Arc> BuildDirected(GraphShape shape)
    {
        var graph = Graph.CreateDirected<int, Arc>();
        AddAll(shape, graph.AddVertex, edge => graph.AddEdge(edge));
        return graph;
    }

    private static UndirectedGraph<int, Arc> BuildUndirected(GraphShape shape)
    {
        var graph = Graph.CreateUndirected<int, Arc>();
        AddAll(shape, graph.AddVertex, edge => graph.AddEdge(edge));
        return graph;
    }

    private static void AddAll(GraphShape shape, Func<int, bool> addVertex, Action<Arc> addEdge)
    {
        foreach (var id in shape.IsolatedFirst)
        {
            addVertex(id);
        }

        foreach (var (source, target, weight) in shape.Edges)
        {
            addEdge(new Arc(source, target, weight));
        }

        for (var id = 0; id < shape.VertexCount; id++)
        {
            addVertex(id);
        }
    }

    private static async Task AssertSameCost<TCost>(
        GraphPath<int, Arc, TCost>? expected,
        GraphPath<int, Arc, TCost>? actual,
        int source,
        int target,
        Func<Arc, TCost> weight,
        bool directed)
        where TCost : struct, System.Numerics.INumber<TCost>
    {
        if (expected is null)
        {
            await Assert.That(actual).IsNull();
            return;
        }

        await Assert.That(actual).IsNotNull();
        await Assert.That(actual.Cost).IsEqualTo(expected.Cost);
        await AssertValidSimplePath(actual, source, target, weight, directed);
    }

    private static async Task AssertValidSimplePath<TCost>(GraphPath<int, Arc, TCost> path, int source, int target, Func<Arc, TCost> weight, bool directed)
        where TCost : struct, System.Numerics.INumber<TCost>
    {
        await Assert.That(path.Source).IsEqualTo(source);
        await Assert.That(path.Target).IsEqualTo(target);
        await Assert.That(path.Edges.Count).IsEqualTo(path.Count - 1);
        await Assert.That(path.Vertices.Distinct().Count()).IsEqualTo(path.Count);

        var sum = TCost.Zero;
        for (var i = 0; i < path.Edges.Count; i++)
        {
            var edge = path.Edges[i];
            var (from, to) = (path[i], path[i + 1]);
            await Assert.That((edge.Source == from && edge.Target == to) || (!directed && edge.Source == to && edge.Target == from)).IsTrue().Because($"Edge {edge} does not connect {from} to {to}.");
            sum += weight(edge);
        }

        await Assert.That(sum).IsEqualTo(path.Cost);
    }

    /// <summary>Costs of every simple path from <paramref name="source"/> to <paramref name="target"/>, one per edge sequence, sorted.</summary>
    private static List<int> SimplePathCosts(int source, int target, Func<int, IEnumerable<(Arc Edge, int Next)>> neighbors)
    {
        var costs = new List<int>();
        var onPath = new HashSet<int> { source };
        Visit(source, 0);
        costs.Sort();
        return costs;

        void Visit(int vertex, int cost)
        {
            if (vertex == target)
            {
                costs.Add(cost);
                return;
            }

            foreach (var (edge, next) in neighbors(vertex).ToArray())
            {
                if (onPath.Add(next))
                {
                    Visit(next, cost + edge.Weight);
                    onPath.Remove(next);
                }
            }
        }
    }

    private static async Task AssertYen(
        List<int> allCosts,
        int source,
        int target,
        bool directed,
        Func<int, IReadOnlyList<GraphPath<int, Arc, int>>> kShortest)
    {
        foreach (var k in new[] { 1, 3, allCosts.Count + 2 })
        {
            var paths = kShortest(k);
            await Assert.That(paths.Select(path => path.Cost)).IsEquivalentTo(allCosts.Take(k), CollectionOrdering.Matching);
            foreach (var path in paths)
            {
                await AssertValidSimplePath(path, source, target, e => e.Weight, directed);
            }

            var distinct = paths.Select(path => string.Join(",", path.Edges.Select(e => e.Id))).Distinct().Count();
            await Assert.That(distinct).IsEqualTo(paths.Count);
        }
    }

    private static async Task AssertYen(int pathCount, int source, int target, Func<int, IReadOnlyList<GraphPath<int, Arc, int>>> kShortest)
    {
        var paths = kShortest(pathCount + 1);
        await Assert.That(paths.Count).IsEqualTo(pathCount);
        await Assert.That(paths.All(path => path.Source == source && path.Target == target && path.Cost == path.Edges.Count)).IsTrue();
        await Assert.That(paths.Select(path => path.Cost)).IsEquivalentTo(paths.Select(path => path.Cost).Order(), CollectionOrdering.Matching);
    }

    /// <summary>An edge with reference identity, so parallel edges with the same weight stay distinct.</summary>
    private sealed class Arc(int source, int target, int weight) : IEdge<int>
    {
        private static int s_next;

        public int Source { get; } = source;

        public int Target { get; } = target;

        public int Weight { get; } = weight;

        public int Id { get; } = Interlocked.Increment(ref s_next);

        public override string ToString() => $"{Source}->{Target} ({Weight})";
    }
}
