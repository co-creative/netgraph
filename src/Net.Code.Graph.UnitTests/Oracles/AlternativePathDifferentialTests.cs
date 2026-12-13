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

    public static TheoryData<int> BidirectionalSeedData() => Seeds(BidirectionalSeeds);

    public static TheoryData<int> YenSeedData() => Seeds(YenSeeds);

    [Theory]
    [MemberData(nameof(BidirectionalSeedData))]
    public void Bidirectional_directed_int_weights_match_dijkstra(int seed)
    {
        var shape = GraphShape.Create(seed);
        var graph = BuildDirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var expected = graph.ShortestPath(source, target, e => e.Weight);
            var actual = graph.BidirectionalShortestPath(source, target, e => e.Weight);
            AssertSameCost(expected, actual, source, target, e => e.Weight, directed: true);
        }
    }

    [Theory]
    [MemberData(nameof(BidirectionalSeedData))]
    public void Bidirectional_undirected_int_weights_match_dijkstra(int seed)
    {
        var shape = GraphShape.Create(seed);
        var graph = BuildUndirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var expected = graph.ShortestPath(source, target, e => e.Weight);
            var actual = graph.BidirectionalShortestPath(source, target, e => e.Weight);
            AssertSameCost(expected, actual, source, target, e => e.Weight, directed: false);
        }
    }

    [Theory]
    [MemberData(nameof(BidirectionalSeedData))]
    public void Bidirectional_double_weights_match_dijkstra(int seed)
    {
        // Halves are exact in binary, so sums in any order are equal and costs can be compared exactly.
        var shape = GraphShape.Create(seed, maxWeight: 7);
        var directed = BuildDirected(shape);
        var undirected = BuildUndirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            AssertSameCost(
                directed.ShortestPath(source, target, e => e.Weight * 0.5),
                directed.BidirectionalShortestPath(source, target, e => e.Weight * 0.5),
                source,
                target,
                e => e.Weight * 0.5,
                directed: true);
            AssertSameCost(
                undirected.ShortestPath(source, target, e => e.Weight * 0.5),
                undirected.BidirectionalShortestPath(source, target, e => e.Weight * 0.5),
                source,
                target,
                e => e.Weight * 0.5,
                directed: false);
        }
    }

    [Theory]
    [MemberData(nameof(YenSeedData))]
    public void Yen_directed_matches_brute_force(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 6, maxWeight: 3);
        var graph = BuildDirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var all = SimplePathCosts(source, target, v => graph.OutEdges(v).Select(e => (e, e.Target)));
            AssertYen(all, source, target, true, k => graph.KShortestPaths(source, target, k, e => e.Weight));
            AssertYen(all.Count, source, target, k => graph.KShortestPaths(source, target, k));
        }
    }

    [Theory]
    [MemberData(nameof(YenSeedData))]
    public void Yen_undirected_matches_brute_force(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 6, maxWeight: 3);
        var graph = BuildUndirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var all = SimplePathCosts(source, target, v => graph.AdjacentEdges(v).Select(e => (e, e.Source == v ? e.Target : e.Source)));
            AssertYen(all, source, target, false, k => graph.KShortestPaths(source, target, k, e => e.Weight));
            AssertYen(all.Count, source, target, k => graph.KShortestPaths(source, target, k));
        }
    }

    [Theory]
    [MemberData(nameof(YenSeedData))]
    public void Yen_first_path_is_the_shortest_path(int seed)
    {
        var shape = GraphShape.Create(seed, maxVertices: 10);
        var graph = BuildDirected(shape);
        foreach (var (source, target) in Pairs(shape))
        {
            var expected = graph.ShortestPath(source, target, e => e.Weight);
            var paths = graph.KShortestPaths(source, target, 1, e => e.Weight);
            if (expected is null)
            {
                Assert.Empty(paths);
                continue;
            }

            var path = Assert.Single(paths);
            Assert.Equal(expected.Vertices, path.Vertices);
            Assert.True(expected.Edges.Select(e => (object)e).SequenceEqual(path.Edges.Select(e => (object)e), ReferenceEqualityComparer.Instance));
        }
    }

    private static TheoryData<int> Seeds(int count)
    {
        var data = new TheoryData<int>();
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

    private static void AssertSameCost<TCost>(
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
            Assert.Null(actual);
            return;
        }

        Assert.NotNull(actual);
        Assert.Equal(expected.Cost, actual.Cost);
        AssertValidSimplePath(actual, source, target, weight, directed);
    }

    private static void AssertValidSimplePath<TCost>(GraphPath<int, Arc, TCost> path, int source, int target, Func<Arc, TCost> weight, bool directed)
        where TCost : struct, System.Numerics.INumber<TCost>
    {
        Assert.Equal(source, path.Source);
        Assert.Equal(target, path.Target);
        Assert.Equal(path.Count - 1, path.Edges.Count);
        Assert.Equal(path.Count, path.Vertices.Distinct().Count());

        var sum = TCost.Zero;
        for (var i = 0; i < path.Edges.Count; i++)
        {
            var edge = path.Edges[i];
            var (from, to) = (path[i], path[i + 1]);
            Assert.True(
                (edge.Source == from && edge.Target == to) || (!directed && edge.Source == to && edge.Target == from),
                $"Edge {edge} does not connect {from} to {to}.");
            sum += weight(edge);
        }

        Assert.Equal(path.Cost, sum);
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

    private static void AssertYen(
        List<int> allCosts,
        int source,
        int target,
        bool directed,
        Func<int, IReadOnlyList<GraphPath<int, Arc, int>>> kShortest)
    {
        foreach (var k in new[] { 1, 3, allCosts.Count + 2 })
        {
            var paths = kShortest(k);
            Assert.Equal(allCosts.Take(k), paths.Select(path => path.Cost));
            foreach (var path in paths)
            {
                AssertValidSimplePath(path, source, target, e => e.Weight, directed);
            }

            var distinct = paths.Select(path => string.Join(",", path.Edges.Select(e => e.Id))).Distinct().Count();
            Assert.Equal(paths.Count, distinct);
        }
    }

    private static void AssertYen(int pathCount, int source, int target, Func<int, IReadOnlyList<GraphPath<int, Arc, int>>> kShortest)
    {
        var paths = kShortest(pathCount + 1);
        Assert.Equal(pathCount, paths.Count);
        Assert.True(paths.All(path => path.Source == source && path.Target == target && path.Cost == path.Edges.Count));
        Assert.Equal(paths.Select(path => path.Cost).Order(), paths.Select(path => path.Cost));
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
