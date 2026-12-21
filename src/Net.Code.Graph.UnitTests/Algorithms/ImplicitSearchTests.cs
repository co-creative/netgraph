using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class ImplicitSearchTests
{
    private readonly record struct P(int X, int Y);

    /// <summary>A struct node that fails loudly if it is ever boxed and compared through <see cref="object.Equals(object?)"/>.</summary>
    private readonly struct Unboxed(int value) : IEquatable<Unboxed>
    {
        public int Value { get; } = value;

        public bool Equals(Unboxed other) => Value == other.Value;

        public override bool Equals(object? obj) => throw new InvalidOperationException("Node was boxed.");

        public override int GetHashCode() => Value;
    }

    /// <summary>A grid with walls; '#' is blocked, digits are the cost to enter a cell (default 1).</summary>
    private sealed class Grid
    {
        private readonly string[] _rows;

        public Grid(params string[] rows) => _rows = rows;

        public int Width => _rows[0].Length;

        public int Height => _rows.Length;

        public bool Open(P p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height && _rows[p.Y][p.X] != '#';

        public int Cost(P p) => char.IsDigit(_rows[p.Y][p.X]) ? _rows[p.Y][p.X] - '0' : 1;

        public IEnumerable<P> Neighbors(P p)
        {
            foreach (var n in new[] { p with { X = p.X + 1 }, p with { Y = p.Y + 1 }, p with { X = p.X - 1 }, p with { Y = p.Y - 1 } })
            {
                if (Open(n))
                {
                    yield return n;
                }
            }
        }

        public IEnumerable<(P Node, int Cost)> WeightedNeighbors(P p) => Neighbors(p).Select(n => (n, Cost(n)));

        public int WriteWeighted(P p, Span<(P Node, int Cost)> destination)
        {
            var count = 0;
            foreach (var n in Neighbors(p))
            {
                destination[count++] = (n, Cost(n));
            }

            return count;
        }

        public int Index(P p) => (p.Y * Width) + p.X;

        public static Grid Random(int seed, int width, int height)
        {
            var random = new Random(seed);
            var rows = new string[height];
            for (var y = 0; y < height; y++)
            {
                rows[y] = new string(Enumerable.Range(0, width)
                    .Select(x => (x, y) == (0, 0) ? '1' : random.Next(5) == 0 ? '#' : (char)('0' + random.Next(0, 10)))
                    .ToArray());
            }

            return new Grid(rows);
        }
    }

    [Test]
    public async Task Breadth_first_finds_the_fewest_steps_to_a_target()
    {
        var grid = new Grid(
            ".....",
            ".###.",
            ".#...",
            ".#.#.",
            "...#.");

        var result = Search.BreadthFirst(new P(0, 0), grid.Neighbors, p => p == new P(4, 4));

        await Assert.That(result.Found).IsTrue();
        await Assert.That(result.Target).IsEqualTo(new P(4, 4));
        await Assert.That(result.Cost).IsEqualTo(8);
        await Assert.That(result.Path.Count).IsEqualTo(9);
        await Assert.That(result.Path[0]).IsEqualTo(new P(0, 0));
        await Assert.That(result.Path[^1]).IsEqualTo(new P(4, 4));
    }

    [Test]
    public async Task Breadth_first_without_target_explores_everything_reachable()
    {
        var grid = new Grid(
            "..#.",
            "..#.");

        var result = Search.BreadthFirst(new P(0, 0), grid.Neighbors);

        await Assert.That(result.Found).IsFalse();
        await Assert.That(result.SettledCount).IsEqualTo(4);
        await Assert.That(result.CostTo(new P(1, 1))).IsEqualTo(2);
        await Assert.That(result.CostTo(new P(3, 0))).IsNull();
        await Assert.That(result.PathTo(new P(3, 0))).IsNull();
        await Assert.That(result.Reached(new P(3, 0))).IsFalse();
        Assert.ThrowsExactly<InvalidOperationException>(() => _ = result.Target);
        Assert.ThrowsExactly<InvalidOperationException>(() => _ = result.Cost);
        Assert.ThrowsExactly<InvalidOperationException>(() => _ = result.Path);
    }

    [Test]
    public async Task Target_predicate_stops_at_the_nearest_match()
    {
        var result = Search.BreadthFirst(0, n => new[] { n + 1, n + 3 }, n => n % 7 == 6);

        await Assert.That(result.Target).IsEqualTo(6);
        await Assert.That(result.Cost).IsEqualTo(2);
        await Assert.That(result.Path).IsEquivalentTo([0, 3, 6], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Start_can_be_the_target()
    {
        await Assert.That(Search.BreadthFirst("a", _ => ["b"], n => n == "a").Cost).IsEqualTo(0);
        await Assert.That(Search.Dijkstra("a", _ => new[] { ("b", 1) }, n => n == "a").Cost).IsEqualTo(0);
    }

    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    public async Task Dijkstra_matches_the_explicit_graph_on_random_grids(int seed)
    {
        var grid = Grid.Random(seed, 12, 9);
        var graph = Graph.CreateDirected<P, WeightedEdge>();
        for (var y = 0; y < grid.Height; y++)
        {
            for (var x = 0; x < grid.Width; x++)
            {
                var p = new P(x, y);
                if (!grid.Open(p))
                {
                    continue;
                }

                graph.AddVertex(p);
                foreach (var (n, cost) in grid.WeightedNeighbors(p))
                {
                    graph.AddEdge(new WeightedEdge(p, n, cost));
                }
            }
        }

        var start = new P(0, 0);
        var expected = graph.Dijkstra(start, e => e.Cost);
        var hashed = Search.Dijkstra(start, grid.WeightedNeighbors);
        var writer = Search.Dijkstra<P, int>(start, grid.WriteWeighted, maxDegree: 4);
        var dense = Search.Dijkstra(start, grid.WeightedNeighbors, options: new SearchOptions<P> { DenseIndex = grid.Index, DenseSize = grid.Width * grid.Height });

        foreach (var vertex in graph.Vertices)
        {
            var want = expected.DistanceTo(vertex);
            await Assert.That(hashed.CostTo(vertex)).IsEqualTo(want);
            await Assert.That(writer.CostTo(vertex)).IsEqualTo(want);
            await Assert.That(dense.CostTo(vertex)).IsEqualTo(want);
            if (want is not null)
            {
                await Assert.That(hashed.PathTo(vertex)!).IsEquivalentTo(expected.PathTo(vertex)!, CollectionOrdering.Matching);
                await Assert.That(dense.PathTo(vertex)!).IsEquivalentTo(expected.PathTo(vertex)!, CollectionOrdering.Matching);
            }
        }

        await Assert.That(hashed.SettledCount).IsEqualTo(expected.Distances.Count);
        await Assert.That(hashed.Settled().Count()).IsEqualTo(expected.Distances.Count);
    }

    [Test]
    [Arguments(11)]
    [Arguments(12)]
    [Arguments(13)]
    public async Task AStar_with_a_consistent_heuristic_finds_the_optimal_cost(int seed)
    {
        var grid = Grid.Random(seed, 15, 15);
        var start = new P(0, 0);
        var all = Search.Dijkstra(start, grid.WeightedNeighbors);
        foreach (var (goal, cost) in all.Settled())
        {
            // Entering a cell costs at least 0, so Manhattan distance scaled by 0 is the only safe bound with zero-cost cells.
            var astar = Search.AStar(start, grid.WeightedNeighbors, p => p == goal, _ => 0);
            await Assert.That(astar.Cost).IsEqualTo(cost);

            var unitGrid = Search.AStar(
                start,
                p => grid.Neighbors(p).Select(n => (n, 1)),
                p => p == goal,
                p => Math.Abs(p.X - goal.X) + Math.Abs(p.Y - goal.Y));
            if (unitGrid.Found)
            {
                await Assert.That(unitGrid.Cost).IsEqualTo(Search.BreadthFirst(start, grid.Neighbors, p => p == goal).Cost);
            }
        }
    }

    [Test]
    public async Task Writer_overload_matches_enumerable_overload()
    {
        var grid = Grid.Random(21, 20, 20);
        var start = new P(0, 0);

        var enumerable = Search.BreadthFirst(start, grid.Neighbors);
        var writer = Search.BreadthFirst(start, (P p, Span<P> buffer) =>
        {
            var count = 0;
            foreach (var n in grid.Neighbors(p))
            {
                buffer[count++] = n;
            }

            return count;
        }, maxDegree: 4);

        await Assert.That(writer.SettledCount).IsEqualTo(enumerable.SettledCount);
        foreach (var (node, cost) in enumerable.Settled())
        {
            await Assert.That(writer.CostTo(node)).IsEqualTo(cost);
            await Assert.That(writer.PathTo(node)!).IsEquivalentTo(enumerable.PathTo(node)!, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Struct_nodes_are_never_boxed()
    {
        static IEnumerable<(Unboxed, int)> Next(Unboxed n) => n.Value < 50 ? [(new Unboxed(n.Value + 1), 1), (new Unboxed(n.Value + 2), 3)] : [];

        var dijkstra = Search.Dijkstra(new Unboxed(0), Next, n => n.Value == 50);
        var bfs = Search.BreadthFirst(new Unboxed(0), n => Next(n).Select(x => x.Item1), n => n.Value == 50);

        await Assert.That(dijkstra.Cost).IsEqualTo(50);
        await Assert.That(bfs.Cost).IsEqualTo(25);
        await Assert.That(dijkstra.CostTo(new Unboxed(50))).IsEqualTo(50);
    }

    [Test]
    public async Task Custom_comparer_defines_node_identity()
    {
        var options = new SearchOptions<string> { Comparer = StringComparer.OrdinalIgnoreCase };

        var next = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { ["a"] = ["B"], ["b"] = ["c", "A"] };

        var result = Search.BreadthFirst(
            "a",
            n => next.GetValueOrDefault(n, []),
            n => StringComparer.OrdinalIgnoreCase.Equals(n, "C"),
            options);

        await Assert.That(result.Found).IsTrue();
        await Assert.That(result.Cost).IsEqualTo(2);
        await Assert.That(result.CostTo("b")).IsEqualTo(1);
        await Assert.That(result.CostTo("A")).IsEqualTo(0);
        await Assert.That(result.Path).IsEquivalentTo(["a", "B", "c"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Negative_or_non_finite_step_costs_are_rejected()
    {
        var negative = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Search.Dijkstra(0, n => new[] { (n + 1, -1) }));
        await Assert.That(negative.ParamName).IsEqualTo("neighbors");

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Search.Dijkstra(0, n => new[] { (n + 1, double.NaN) }));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Search.AStar(0, n => new[] { (n + 1, 1d) }, n => n == 3, _ => double.PositiveInfinity));
    }

    [Test]
    public void Writer_returning_more_than_max_degree_is_rejected()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Search.BreadthFirst(0, (int _, Span<int> _) => 5, maxDegree: 4));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Search.BreadthFirst(0, (int _, Span<int> _) => 0, maxDegree: 0));
    }

    [Test]
    public void Dense_index_is_validated()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            Search.BreadthFirst(0, n => new[] { n + 1 }, options: new SearchOptions<int> { DenseIndex = n => n }));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            Search.BreadthFirst(0, n => new[] { n + 1 }, options: new SearchOptions<int> { DenseIndex = n => n, DenseSize = 3 }));
    }

    [Test]
    public void Integer_cost_overflow_throws_instead_of_wrapping()
    {
        Assert.ThrowsExactly<OverflowException>(() => Search.Dijkstra(0, n => new[] { (n + 1, int.MaxValue) }, n => n == 3));
    }

    private readonly record struct WeightedEdge(P Source, P Target, int Cost) : IEdge<P>;
}
