using BenchmarkDotNet.Attributes;

namespace Net.Code.Graph.Benchmarks;

/// <summary>Edmonds-Karp maximum flow on a weighted grid, from one corner to the opposite one.</summary>
[MemoryDiagnoser]
public class FlowBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _graph = null!;

    [Params(100)]
    public int Side { get; set; }

    [GlobalSetup]
    public void Setup() => _graph = Graph.CreateDirected<int, WeightedEdge>(Fixtures.Grid(Side));

    [Benchmark]
    public double EdmondsKarp() => _graph.EdmondsKarpMaxFlow(0, (Side * Side) - 1, e => e.Weight).MaxFlow;
}

/// <summary>Greedy maximal and Hopcroft-Karp maximum matching on a random bipartite graph.</summary>
[MemoryDiagnoser]
public class MatchingBenchmarks
{
    private UndirectedGraph<int, WeightedEdge> _graph = null!;

    [Params(50_000)]
    public int Side { get; set; }

    [GlobalSetup]
    public void Setup() => _graph = Graph.CreateUndirected<int, WeightedEdge>(Fixtures.Bipartite(Side, 3));

    [Benchmark]
    public int GreedyMaximal() => _graph.GreedyMaximalMatching().Size;

    [Benchmark]
    public int HopcroftKarp() => _graph.HopcroftKarpMaximumBipartiteMatching(v => v < Side).Size;
}

/// <summary>Greedy coloring of a sparse random undirected graph.</summary>
[MemoryDiagnoser]
public class ColoringBenchmarks
{
    private UndirectedGraph<int, WeightedEdge> _graph = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup() => _graph = Graph.CreateUndirected<int, WeightedEdge>(Fixtures.SparseRandomWithoutLoops(Vertices, 4));

    [Benchmark]
    public int GreedyColoring() => _graph.GreedyColoring().ColorCount;
}

/// <summary>Eulerian circuit of an undirected graph made of four random Hamiltonian cycles.</summary>
[MemoryDiagnoser]
public class EulerianBenchmarks
{
    private UndirectedGraph<int, WeightedEdge> _graph = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup() => _graph = Graph.CreateUndirected<int, WeightedEdge>(Fixtures.EulerianCycles(Vertices, 4));

    [Benchmark]
    public int EulerianTraversal() => _graph.EulerianTraversal().EdgePath.Count;
}

/// <summary>Degrees of every vertex, and eccentricities, radius and diameter from one Dijkstra per vertex.</summary>
[MemoryDiagnoser]
public class MeasurementBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _directed = null!;
    private UndirectedGraph<int, WeightedEdge> _undirected = null!;
    private DirectedAdjacencyGraph<int, WeightedEdge> _large = null!;

    [Params(1_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var edges = Fixtures.SparseRandom(Vertices, 4);
        _directed = Graph.CreateDirected<int, WeightedEdge>(edges);
        _undirected = Graph.CreateUndirected<int, WeightedEdge>(edges);
        _large = Graph.CreateDirected<int, WeightedEdge>(Fixtures.SparseRandom(100_000, 4));
    }

    [Benchmark]
    public double DistanceMetrics_Directed() => _directed.DistanceMetrics(e => e.Weight).Diameter;

    [Benchmark]
    public double DistanceMetrics_Undirected() => _undirected.DistanceMetrics(e => e.Weight).Diameter;

    [Benchmark]
    public int InDegrees_100000() => _large.InDegrees().Count;
}

/// <summary>PageRank on a large sparse graph, and closeness and betweenness centrality on a smaller one.</summary>
[MemoryDiagnoser]
public class RankingBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _large = null!;
    private DirectedAdjacencyGraph<int, WeightedEdge> _directed = null!;
    private UndirectedGraph<int, WeightedEdge> _undirected = null!;

    [Params(2_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _large = Graph.CreateDirected<int, WeightedEdge>(Fixtures.SparseRandom(100_000, 4));
        var edges = Fixtures.SparseRandom(Vertices, 4);
        _directed = Graph.CreateDirected<int, WeightedEdge>(edges);
        _undirected = Graph.CreateUndirected<int, WeightedEdge>(edges);
    }

    [Benchmark]
    public int PageRank_100000() => _large.PageRank().IterationCount;

    [Benchmark]
    public object Centrality_Directed() => _directed.CentralityMetrics();

    [Benchmark]
    public object Centrality_Undirected() => _undirected.CentralityMetrics();
}

/// <summary>Edge and vertex connectivity of a small connected undirected graph.</summary>
[MemoryDiagnoser]
public class ResilienceBenchmarks
{
    private UndirectedGraph<int, WeightedEdge> _graph = null!;

    [Params(40)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup() => _graph = Graph.CreateUndirected<int, WeightedEdge>(Fixtures.SparseRandom(Vertices, 4));

    [Benchmark]
    public object ConnectivityResilience() => _graph.ConnectivityResilience();
}
