using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class TravelingSalesmanTests
{
    private sealed record Road(string Source, string Target, double Km) : IEdge<string>;

    [Fact]
    public void Points_on_a_circle_are_toured_in_circle_order()
    {
        const int n = 9;
        var order = Enumerable.Range(0, n).OrderBy(i => (i * 4) % n).ToArray();
        var graph = Graph.CreateUndirected<int, WEdge<int>>();
        foreach (var u in order)
        {
            foreach (var v in order.Where(v => v > u))
            {
                graph.AddEdge(new WEdge<int>(u, v, 0));
            }
        }

        double Chord(WEdge<int> edge) => 2 * Math.Sin(Math.PI * Math.Abs(edge.Source - edge.Target) / n);
        var tour = graph.ApproximateTravelingSalesmanTour(Chord);

        Assert.Equal(n * Chord(new WEdge<int>(0, 1, 0)), tour.Cost, 9);
        Assert.Equal(n, tour.Order.Count);
        Assert.Equal(n + 1, tour.Vertices.Count);
    }

    [Fact]
    public void Missing_edges_are_bridged_by_shortest_paths()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("a", "b", 1), new("b", "c", 2)]);

        var tour = graph.ApproximateTravelingSalesmanTour(road => road.Km);

        Assert.Equal(["a", "b", "c"], tour.Order);
        Assert.Equal(["a", "b", "c", "b", "a"], tour.Vertices);
        Assert.Equal(6, tour.Cost);
        Assert.Equal(4, tour.Edges.Count);
    }

    [Fact]
    public void Tour_starts_at_the_given_vertex()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("a", "b", 1), new("b", "c", 1), new("c", "a", 1)]);

        var tour = graph.ApproximateTravelingSalesmanTour("b", road => road.Km);

        Assert.Equal("b", tour.Order[0]);
        Assert.Equal("b", tour.Vertices[^1]);
        Assert.Equal(3, tour.Cost);
    }

    [Fact]
    public void Small_graphs()
    {
        Assert.Empty(Graph.CreateUndirected<string, Road>().ApproximateTravelingSalesmanTour(road => road.Km).Order);

        var single = Graph.CreateUndirected<string, Road>();
        single.AddVertex("a");
        var one = single.ApproximateTravelingSalesmanTour(road => road.Km);
        Assert.Equal(["a"], one.Vertices);
        Assert.Equal(0, one.Cost);
    }

    [Fact]
    public void Invalid_input_is_rejected()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("a", "b", 1), new("c", "d", 1)]);

        Assert.Throws<InvalidOperationException>(() => graph.ApproximateTravelingSalesmanTour(road => road.Km));
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.ApproximateTravelingSalesmanTour(_ => -1d));
        Assert.Throws<ArgumentException>(() => graph.ApproximateTravelingSalesmanTour("x", road => road.Km));
        Assert.Throws<ArgumentNullException>(() => graph.ApproximateTravelingSalesmanTour(null!));
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<string, Road>)null!).ApproximateTravelingSalesmanTour(road => road.Km));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => GraphGenerators.Complete(5).ApproximateTravelingSalesmanTour(_ => 1d, cancellation.Token));
    }

    [Fact]
    public void Results_cannot_be_mutated_through_a_cast()
    {
        var tour = GraphGenerators.Complete(4).ApproximateTravelingSalesmanTour(_ => 1d);

        ReadOnlyAssert.Collection(tour.Order);
        ReadOnlyAssert.Collection(tour.Vertices);
        ReadOnlyAssert.Collection(tour.Edges);
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 150; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Tour_is_valid_never_beats_the_optimum_and_is_two_opt_optimal(int seed)
    {
        var random = new Random(seed);
        var n = random.Next(2, 8);
        var graph = Graph.CreateUndirected<Cell, WEdge<Cell>>();
        for (var u = 0; u < n; u++)
        {
            for (var v = u + 1; v < n; v++)
            {
                if (v == u + 1 || random.Next(3) > 0)
                {
                    graph.AddEdge(new WEdge<Cell>(new Cell(u, 0), new Cell(v, 0), random.Next(1, 20)));
                }
            }
        }

        var tour = graph.ApproximateTravelingSalesmanTour(edge => edge.Weight);
        var distance = Distances(graph, n);

        Assert.Equal(Enumerable.Range(0, n), tour.Order.Select(cell => cell.X).Order());
        Assert.Equal(tour.Vertices[0], tour.Vertices[^1]);
        for (var i = 0; i < tour.Edges.Count; i++)
        {
            var edge = tour.Edges[i];
            Assert.True((edge.Source, edge.Target) == (tour.Vertices[i], tour.Vertices[i + 1]) || (edge.Target, edge.Source) == (tour.Vertices[i], tour.Vertices[i + 1]));
        }

        Assert.Equal(tour.Edges.Sum(edge => edge.Weight), tour.Cost);
        var stops = tour.Order.Select(cell => cell.X).ToArray();
        Assert.Equal(Enumerable.Range(0, n).Sum(i => distance[stops[i], stops[(i + 1) % n]]), tour.Cost);
        Assert.True(tour.Cost >= Optimum(distance, n) - 1e-9);
        for (var i = 0; i < n - 2; i++)
        {
            for (var j = i + 2; j < n; j++)
            {
                var (a, b, c, d) = (stops[i], stops[i + 1], stops[j], stops[(j + 1) % n]);
                if (d != a)
                {
                    Assert.True(distance[a, c] + distance[b, d] >= distance[a, b] + distance[c, d] - 1e-9);
                }
            }
        }
    }

    private static double[,] Distances(UndirectedGraph<Cell, WEdge<Cell>> graph, int n)
    {
        var distance = new double[n, n];
        for (var u = 0; u < n; u++)
        {
            for (var v = 0; v < n; v++)
            {
                distance[u, v] = u == v ? 0 : double.PositiveInfinity;
            }
        }

        foreach (var edge in graph.Edges)
        {
            var (u, v) = (edge.Source.X, edge.Target.X);
            distance[u, v] = distance[v, u] = Math.Min(distance[u, v], edge.Weight);
        }

        for (var k = 0; k < n; k++)
        {
            for (var u = 0; u < n; u++)
            {
                for (var v = 0; v < n; v++)
                {
                    distance[u, v] = Math.Min(distance[u, v], distance[u, k] + distance[k, v]);
                }
            }
        }

        return distance;
    }

    private static double Optimum(double[,] distance, int n)
    {
        var best = double.PositiveInfinity;
        foreach (var permutation in Permutations([.. Enumerable.Range(1, n - 1)]))
        {
            var cost = distance[0, permutation.Length == 0 ? 0 : permutation[0]];
            for (var i = 0; i + 1 < permutation.Length; i++)
            {
                cost += distance[permutation[i], permutation[i + 1]];
            }

            cost += distance[permutation.Length == 0 ? 0 : permutation[^1], 0];
            best = Math.Min(best, cost);
        }

        return best;
    }

    private static IEnumerable<int[]> Permutations(int[] items)
    {
        if (items.Length <= 1)
        {
            yield return items;
            yield break;
        }

        for (var i = 0; i < items.Length; i++)
        {
            foreach (var rest in Permutations([.. items[..i], .. items[(i + 1)..]]))
            {
                yield return [items[i], .. rest];
            }
        }
    }
}
