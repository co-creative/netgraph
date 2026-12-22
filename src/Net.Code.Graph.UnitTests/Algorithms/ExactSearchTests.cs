using Net.Code.Graph.Algorithms.Exact;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

/// <summary>The exact searches against brute force on small graphs, on known graphs, and at their limits.</summary>
public sealed class ExactSearchTests
{
    private static readonly int[] StepLimits = [0, 1, 2, 5, 20];

    public static IEnumerable<int> Seeds() => Enumerable.Range(0, 200);

    [Test]
    public void Negative_limits_are_rejected()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ExactSearchOptions { TimeLimit = TimeSpan.FromSeconds(-1) });
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ExactSearchOptions { MaxSteps = -1 });
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Coloring_agrees_with_brute_force(int seed)
    {
        var graph = GraphShape.Create(seed, maxVertices: 9).WithoutSelfLoops().ToUndirected(VertexKinds.String);

        var result = graph.MinimumColoring();

        await Assert.That(result.IsOptimal).IsTrue();
        await Assert.That(result.ColorCount).IsEqualTo(ChromaticNumber(graph));
        await Assert.That(result.LowerBound).IsEqualTo(result.ColorCount);
        await AssertProper(graph, result);
        foreach (var steps in StepLimits)
        {
            var limited = graph.MinimumColoring(new ExactSearchOptions { MaxSteps = steps });
            await AssertProper(graph, limited);
            await Assert.That(limited.LowerBound <= result.ColorCount && limited.ColorCount >= result.ColorCount).IsTrue();
            await Assert.That(limited.IsOptimal).IsEqualTo(limited.LowerBound == limited.ColorCount);
            await Assert.That(limited.ColorCount <= graph.GreedyColoring().ColorCount).IsTrue();
        }
    }

    [Test]
    public async Task Coloring_of_known_graphs()
    {
        // The Mycielski construction from a 5-cycle: no triangle, and 4 colors (the Groetzsch graph), then 5.
        var groetzsch = Mycielski(GraphGenerators.Cycle(5));
        await Assert.That(groetzsch.MinimumColoring().ColorCount).IsEqualTo(4);
        await Assert.That(groetzsch.MinimumColoring().Clique.Count).IsEqualTo(2);
        await Assert.That(Mycielski(groetzsch).MinimumColoring().ColorCount).IsEqualTo(5);
        await Assert.That(Petersen().MinimumColoring().ColorCount).IsEqualTo(3);
        await Assert.That(GraphGenerators.Complete(12).MinimumColoring().ColorCount).IsEqualTo(12);

        // Two components with different needs: the larger need decides.
        var two = Graph.CreateUndirected<int>([(1, 2), (2, 3), (3, 4), (4, 5), (5, 1), (10, 11), (11, 12), (12, 13), (13, 10), (10, 12), (11, 13)]);
        await Assert.That(two.MinimumColoring().ColorCount).IsEqualTo(4);
        await Assert.That(two.MinimumColoring().Clique).IsEquivalentTo([10, 11, 12, 13]);
    }

    [Test]
    public async Task Coloring_beats_an_unlucky_greedy_order()
    {
        // The crown graph in the order a0, b0, a1, b1, ...: greedy needs a color per pair.
        var graph = Graph.CreateUndirected<string, Edge<string>>();
        for (var i = 0; i < 6; i++)
        {
            graph.AddVertex($"a{i}");
            graph.AddVertex($"b{i}");
        }

        for (var i = 0; i < 6; i++)
        {
            for (var j = 0; j < 6; j++)
            {
                if (i != j)
                {
                    graph.AddEdge(new Edge<string>($"a{i}", $"b{j}"));
                }
            }
        }

        await Assert.That(graph.GreedyColoring().ColorCount).IsEqualTo(6);
        await Assert.That(graph.Algorithms().Coloring().Minimum().ColorCount).IsEqualTo(2);
    }

    [Test]
    public async Task Coloring_verification_claims_optimal_only_with_a_clique_of_that_size()
    {
        var complete = GraphGenerators.Complete(4);
        var cycle = GraphGenerators.Cycle(5);

        var proved = complete.MinimumColoring().Verify(complete);
        var feasible = cycle.MinimumColoring().Verify(cycle);

        await Assert.That((proved.IsValid, proved.Claim)).IsEqualTo((true, CertificateClaim.Optimal));
        await Assert.That((feasible.IsValid, feasible.Claim)).IsEqualTo((true, CertificateClaim.Feasible));

        // The clique of the complete graph is no clique of a graph with an edge less.
        var fewer = Graph.CreateUndirected<int>([.. complete.Edges.Skip(1).Select(edge => (edge.Source, edge.Target))]);
        await Assert.That(complete.MinimumColoring().Verify(fewer).IsValid).IsFalse();
    }

    [Test]
    public async Task Coloring_edge_cases()
    {
        var empty = Graph.CreateUndirected<int>();
        await Assert.That(empty.MinimumColoring().ColorCount).IsEqualTo(0);
        await Assert.That(empty.MinimumColoring().IsOptimal).IsTrue();

        var single = Graph.CreateUndirected<int>();
        single.AddVertex(7);
        await Assert.That(single.MinimumColoring().ColorCount).IsEqualTo(1);
        await Assert.That(single.MinimumColoring().GetColor(8)).IsEqualTo(-1);

        Assert.ThrowsExactly<InvalidOperationException>(() => Graph.CreateUndirected<int>([(1, 1)]).MinimumColoring());
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<int, Edge<int>>)null!).MinimumColoring());
        Assert.ThrowsExactly<OperationCanceledException>(() => GraphGenerators.Cycle(5).MinimumColoring(cancellationToken: Cancelled()));
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Hamiltonian_cycle_agrees_with_brute_force(int seed)
    {
        var shape = DenseShape(seed);
        var undirected = shape.ToUndirected(VertexKinds.String);
        var directed = shape.ToDirected(VertexKinds.String);

        var one = undirected.HamiltonianCycle();
        var other = directed.HamiltonianCycle();

        await Assert.That(one.Status).IsEqualTo(HasCycle(undirected.Vertices, undirected.Edges, directed: false) ? HamiltonianCycleStatus.Found : HamiltonianCycleStatus.DoesNotExist);
        await Assert.That(other.Status).IsEqualTo(HasCycle(directed.Vertices, directed.Edges, directed: true) ? HamiltonianCycleStatus.Found : HamiltonianCycleStatus.DoesNotExist);
        await AssertCycle(one, undirected.VertexCount, directed: false);
        await AssertCycle(other, directed.VertexCount, directed: true);
        foreach (var steps in StepLimits)
        {
            var limited = undirected.HamiltonianCycle(new ExactSearchOptions { MaxSteps = steps });
            await Assert.That(limited.Status == one.Status || limited.Status == HamiltonianCycleStatus.Undecided).IsTrue();
            await AssertCycle(limited, undirected.VertexCount, directed: false);
        }
    }

    [Test]
    public async Task Hamiltonian_cycles_of_known_graphs()
    {
        await Assert.That(Petersen().HamiltonianCycle().Status).IsEqualTo(HamiltonianCycleStatus.DoesNotExist);
        await Assert.That(GraphGenerators.Cycle(500).HamiltonianCycle().Status).IsEqualTo(HamiltonianCycleStatus.Found);
        await Assert.That(GraphGenerators.Grid(6, 6).HamiltonianCycle().Status).IsEqualTo(HamiltonianCycleStatus.Found);

        // 49 cells: the two colors of the board differ in size, so no search is needed.
        await Assert.That(GraphGenerators.Grid(7, 7).HamiltonianCycle(new ExactSearchOptions { MaxSteps = 0 }).Status).IsEqualTo(HamiltonianCycleStatus.DoesNotExist);

        // Two complete graphs that share one vertex: a cycle would pass it twice.
        var shared = Graph.CreateUndirected<int>();
        foreach (var group in new[] { Enumerable.Range(0, 12).ToArray(), [0, .. Enumerable.Range(20, 11)] })
        {
            foreach (var (u, v) in group.SelectMany(u => group.Where(v => v > u).Select(v => (u, v))))
            {
                shared.AddEdge(new Edge<int>(u, v));
            }
        }

        await Assert.That(shared.HamiltonianCycle(new ExactSearchOptions { MaxSteps = 0 }).Status).IsEqualTo(HamiltonianCycleStatus.DoesNotExist);
    }

    [Test]
    public async Task Hamiltonian_cycles_of_one_and_two_vertices()
    {
        await Assert.That(Graph.CreateUndirected<int>().HamiltonianCycle().Status).IsEqualTo(HamiltonianCycleStatus.DoesNotExist);
        await Assert.That(Graph.CreateUndirected<int>([(1, 1)]).HamiltonianCycle().Status).IsEqualTo(HamiltonianCycleStatus.Found);
        await Assert.That(Graph.CreateUndirected<int>([(1, 2)]).HamiltonianCycle().Status).IsEqualTo(HamiltonianCycleStatus.DoesNotExist);
        await Assert.That(Graph.CreateDirected<int>([(1, 2)]).HamiltonianCycle().Status).IsEqualTo(HamiltonianCycleStatus.DoesNotExist);
        await Assert.That(Graph.CreateDirected<int>([(1, 2), (2, 1)]).HamiltonianCycle().Vertices).IsEquivalentTo([1, 2, 1], CollectionOrdering.Matching);

        var parallel = Graph.CreateUndirected<int, WEdge<int>>([new(1, 2, 0, 1), new(1, 2, 0, 2)]);
        await Assert.That(parallel.HamiltonianCycle().Edges.Select(edge => edge.Id)).IsEquivalentTo([1, 2], CollectionOrdering.Matching);
    }

    [Test]
    public void Hamiltonian_cycle_rejects_bad_calls()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyUndirectedGraph<int, Edge<int>>)null!).HamiltonianCycle());
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).HamiltonianCycle());
        Assert.ThrowsExactly<OperationCanceledException>(() => GraphGenerators.Complete(5).HamiltonianCycle(cancellationToken: Cancelled()));
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Tour_agrees_with_brute_force(int seed)
    {
        var random = new Random(seed);
        var graph = GraphShape.Connected(seed, maxVertices: 8).ToUndirected(VertexKinds.String);

        // Every other seed has weights that are no whole numbers, which take another path through the bounds.
        var scale = seed % 2 == 0 ? 1d : Math.PI / 3;
        double Weight(WEdge<string> edge) => edge.Weight * scale;

        var result = graph.OptimalTravelingSalesmanTour(Weight);
        var optimum = ShortestTour(graph, Weight);

        await Assert.That(result.IsOptimal).IsTrue();
        await Assert.That(result.LowerBound).IsEqualTo(result.Tour.Cost);
        await Assert.That(Math.Abs(result.Tour.Cost - optimum) <= 1e-7).IsTrue().Because($"{result.Tour.Cost} against {optimum}");
        await AssertTour(graph, result.Tour, Weight);
        foreach (var steps in StepLimits)
        {
            var limited = graph.OptimalTravelingSalesmanTour(Weight, new ExactSearchOptions { MaxSteps = steps });
            await AssertTour(graph, limited.Tour, Weight);
            await Assert.That(limited.LowerBound <= optimum + 1e-7).IsTrue();
            await Assert.That(limited.LowerBound <= limited.Tour.Cost).IsTrue();
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task Tour_of_points_in_the_plane_agrees_with_dynamic_programming(int seed)
    {
        const int n = 13;
        var random = new Random(seed);
        var points = Enumerable.Range(0, n).Select(_ => (X: random.NextDouble(), Y: random.NextDouble())).ToArray();
        double Length(Edge<int> edge) => Math.Sqrt(Math.Pow(points[edge.Source].X - points[edge.Target].X, 2) + Math.Pow(points[edge.Source].Y - points[edge.Target].Y, 2));

        var graph = GraphGenerators.Complete(n);
        var result = graph.OptimalTravelingSalesmanTour(Length);

        await Assert.That(result.IsOptimal).IsTrue();
        await Assert.That(Math.Abs(result.Tour.Cost - HeldKarp(n, (u, v) => Length(new Edge<int>(u, v)))) < 1e-9).IsTrue();
    }

    [Test]
    public async Task Tour_edge_cases()
    {
        var empty = Graph.CreateUndirected<int>().OptimalTravelingSalesmanTour(_ => 1);
        await Assert.That(empty.IsOptimal).IsTrue();
        await Assert.That(empty.Tour.Order).IsEmpty();

        var graph = GraphGenerators.Complete(5);
        await Assert.That(graph.OptimalTravelingSalesmanTour(_ => 0).Tour.Cost).IsEqualTo(0);
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.OptimalTravelingSalesmanTour(null!));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => graph.OptimalTravelingSalesmanTour(_ => double.NaN));
        Assert.ThrowsExactly<InvalidOperationException>(() => Graph.CreateUndirected<int>([(1, 2), (3, 4)]).OptimalTravelingSalesmanTour(_ => 1));
        Assert.ThrowsExactly<OperationCanceledException>(() => graph.OptimalTravelingSalesmanTour(_ => 1, cancellationToken: Cancelled()));
    }

    [Test]
    public async Task A_time_limit_stops_a_hard_search()
    {
        // Random graphs of 150 vertices with half of all edges are far beyond an exact coloring.
        var random = new Random(5);
        var graph = Graph.CreateUndirected<int>(
            [.. Enumerable.Range(0, 150).SelectMany(u => Enumerable.Range(u + 1, 149 - u).Select(v => (u, v))).Where(_ => random.Next(2) == 0)]);

        var result = graph.MinimumColoring(new ExactSearchOptions { TimeLimit = TimeSpan.FromMilliseconds(100) });

        await Assert.That(result.IsOptimal).IsFalse();
        await Assert.That(result.LowerBound < result.ColorCount).IsTrue();
        await AssertProper(graph, result);
    }

    private static CancellationToken Cancelled() => new(canceled: true);

    private static async Task AssertProper<TVertex, TEdge>(UndirectedGraph<TVertex, TEdge> graph, ExactColoringResult<TVertex> result)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var verification = result.Verify(graph);
        await Assert.That(verification.Violations).IsEmpty();
        await Assert.That(result.Colors.Count).IsEqualTo(graph.VertexCount);
        await Assert.That(result.Colors.Values.Distinct().Count()).IsEqualTo(result.ColorCount);
    }

    private static async Task AssertCycle<TVertex, TEdge>(HamiltonianCycleResult<TVertex, TEdge> result, int vertexCount, bool directed)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        if (result.Status != HamiltonianCycleStatus.Found)
        {
            await Assert.That(result.Vertices).IsEmpty();
            await Assert.That(result.Edges).IsEmpty();
            return;
        }

        await Assert.That(result.Vertices.Count).IsEqualTo(vertexCount + 1);
        await Assert.That(result.Vertices[^1]).IsEqualTo(result.Vertices[0]);
        await Assert.That(result.Vertices.Skip(1).Distinct().Count()).IsEqualTo(vertexCount);
        await Assert.That(result.Edges.Distinct().Count()).IsEqualTo(vertexCount);
        for (var i = 0; i < vertexCount; i++)
        {
            var (from, to, edge) = (result.Vertices[i], result.Vertices[i + 1], result.Edges[i]);
            var forward = Equals(edge.Source, from) && Equals(edge.Target, to);
            await Assert.That(forward || (!directed && Equals(edge.Source, to) && Equals(edge.Target, from))).IsTrue();
        }
    }

    private static async Task AssertTour<TVertex, TEdge>(UndirectedGraph<TVertex, TEdge> graph, Net.Code.Graph.Algorithms.Tours.TourResult<TVertex, TEdge> tour, Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        await Assert.That(tour.Order).IsEquivalentTo(graph.Vertices);
        await Assert.That(tour.Vertices[^1]).IsEqualTo(tour.Vertices[0]);
        await Assert.That(tour.Vertices[0]).IsEqualTo(graph.Vertices.First());
        await Assert.That(Math.Abs(tour.Cost - tour.Edges.Sum(weight)) < 1e-9).IsTrue();
    }

    /// <summary>A shape with enough edges that some graphs have a Hamiltonian cycle and others don't.</summary>
    private static GraphShape DenseShape(int seed)
    {
        var random = new Random(seed);
        var n = random.Next(1, 8);
        var edges = Enumerable.Range(0, random.Next(n, (n * 4) + 1)).Select(_ => (random.Next(n), random.Next(n), 0)).ToArray();
        return new GraphShape(seed, n, edges, [.. Enumerable.Range(0, n)]);
    }

    private static int ChromaticNumber<TVertex, TEdge>(UndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = graph.Vertices.ToList();
        var pairs = graph.Edges.Select(edge => (A: vertices.IndexOf(edge.Source), B: vertices.IndexOf(edge.Target))).ToArray();
        var colors = new int[vertices.Count];
        var k = 0;
        while (!Extend(0))
        {
            k++;
        }

        return k;

        bool Extend(int v)
        {
            if (v == colors.Length)
            {
                return true;
            }

            for (colors[v] = 0; colors[v] < k; colors[v]++)
            {
                if (pairs.All(pair => Math.Max(pair.A, pair.B) != v || colors[pair.A] != colors[pair.B]) && Extend(v + 1))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Tries every order of the vertices, counting the edges between consecutive ones.</summary>
    private static bool HasCycle<TVertex, TEdge>(IEnumerable<TVertex> vertexSet, IEnumerable<TEdge> edges, bool directed)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = vertexSet.ToList();
        var n = vertices.Count;
        var count = new int[n, n];
        foreach (var edge in edges)
        {
            var (s, t) = (vertices.IndexOf(edge.Source), vertices.IndexOf(edge.Target));
            count[s, t]++;
            if (!directed && s != t)
            {
                count[t, s]++;
            }
        }

        return n switch
        {
            0 => false,
            1 => count[0, 0] > 0,
            2 => directed ? count[0, 1] > 0 && count[1, 0] > 0 : count[0, 1] > 1,
            _ => Walk(0, 1),
        };

        bool Walk(int at, int visited)
        {
            if (visited == (1 << n) - 1)
            {
                return count[at, 0] > 0;
            }

            return Enumerable.Range(1, n - 1).Any(v => (visited & (1 << v)) == 0 && count[at, v] > 0 && Walk(v, visited | (1 << v)));
        }
    }

    private static double ShortestTour<TVertex, TEdge>(UndirectedGraph<TVertex, TEdge> graph, Func<TEdge, double> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var distances = graph.Vertices.Select(vertex => graph.Dijkstra(vertex, weight)).ToArray();
        var vertices = graph.Vertices.ToArray();
        return HeldKarp(vertices.Length, (u, v) => distances[u].Distances[vertices[v]]);
    }

    /// <summary>The Held-Karp dynamic program over subsets.</summary>
    private static double HeldKarp(int n, Func<int, int, double> distance)
    {
        if (n < 2)
        {
            return 0d;
        }

        var best = new double[1 << n, n];
        for (var set = 0; set < 1 << n; set++)
        {
            for (var v = 0; v < n; v++)
            {
                best[set, v] = double.PositiveInfinity;
            }
        }

        best[1, 0] = 0d;
        for (var set = 1; set < 1 << n; set++)
        {
            for (var u = 0; u < n; u++)
            {
                for (var v = 0; v < n && !double.IsPositiveInfinity(best[set, u]); v++)
                {
                    if ((set & (1 << v)) == 0)
                    {
                        best[set | (1 << v), v] = Math.Min(best[set | (1 << v), v], best[set, u] + distance(u, v));
                    }
                }
            }
        }

        return Enumerable.Range(1, n - 1).Min(v => best[(1 << n) - 1, v] + distance(v, 0));
    }

    private static UndirectedGraph<int, Edge<int>> Petersen() => Graph.CreateUndirected<int>(
        [.. Enumerable.Range(0, 5).SelectMany(i => new[] { (i, (i + 1) % 5), (i, i + 5), (i + 5, ((i + 2) % 5) + 5) })]);

    private static UndirectedGraph<int, Edge<int>> Mycielski(IReadOnlyUndirectedGraph<int, Edge<int>> graph)
    {
        var n = graph.VertexCount;
        return Graph.CreateUndirected<int>(
            [.. graph.Edges.SelectMany(edge => new[] { (edge.Source, edge.Target), (edge.Source, n + edge.Target), (n + edge.Source, edge.Target) })
                .Concat(Enumerable.Range(0, n).Select(v => (n + v, 2 * n)))]);
    }
}
