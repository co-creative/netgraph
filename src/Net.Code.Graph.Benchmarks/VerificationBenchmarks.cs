using BenchmarkDotNet.Attributes;
using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.Matching;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Algorithms.Structure;

namespace Net.Code.Graph.Benchmarks;

// Each class times an algorithm (the baseline) and the checker of its result on the same graph, so the Ratio column
// is the cost of Verify relative to the algorithm. The results are recorded in dev/, not claimed in docs/.

/// <summary>Dijkstra from one vertex of a sparse random graph, and the shortest-path checker.</summary>
[MemoryDiagnoser]
public class ShortestPathVerificationBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _graph = null!;
    private ShortestPathResult<int, WeightedEdge, double> _result = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateDirected<int, WeightedEdge>(Fixtures.SparseRandom(Vertices, 4));
        _result = _graph.Dijkstra(0, e => e.Weight);
    }

    [Benchmark(Baseline = true)]
    public int Dijkstra() => _graph.Dijkstra(0, e => e.Weight).Distances.Count;

    [Benchmark]
    public bool Verify() => _result.Verify(_graph, e => e.Weight).IsValid;
}

/// <summary>Topological sort of a random acyclic graph, and the order checker.</summary>
[MemoryDiagnoser]
public class TopologicalSortVerificationBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _graph = null!;
    private TopologicalSortResult<int> _result = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateDirected<int, WeightedEdge>(Fixtures.RandomDag(Vertices, 4));
        _result = _graph.TopologicalSort();
    }

    [Benchmark(Baseline = true)]
    public int TopologicalSort() => _graph.TopologicalSort().Order.Count;

    [Benchmark]
    public bool Verify() => _result.Verify(_graph).IsValid;
}

/// <summary>Strongly connected components of a sparse random graph, and the component checker.</summary>
[MemoryDiagnoser]
public class StrongComponentsVerificationBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _graph = null!;
    private ConnectedComponentsResult<int> _result = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateDirected<int, WeightedEdge>(Fixtures.SparseRandom(Vertices, 4));
        _result = _graph.StronglyConnectedComponents();
    }

    [Benchmark(Baseline = true)]
    public int StronglyConnectedComponents() => _graph.StronglyConnectedComponents().ComponentCount;

    [Benchmark]
    public bool Verify() => _result.Verify(_graph, ComponentKind.Strong).IsValid;
}

/// <summary>Kruskal's minimum spanning forest of a sparse random undirected graph, and the cycle-property checker.</summary>
[MemoryDiagnoser]
public class SpanningForestVerificationBenchmarks
{
    private UndirectedGraph<int, WeightedEdge> _graph = null!;
    private MinimumSpanningForestResult<int, WeightedEdge, double> _result = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateUndirected<int, WeightedEdge>(Fixtures.SparseRandomWithoutLoops(Vertices, 4));
        _result = _graph.KruskalMinimumSpanningForest(e => e.Weight);
    }

    [Benchmark(Baseline = true)]
    public int Kruskal() => _graph.KruskalMinimumSpanningForest(e => e.Weight).Edges.Count;

    [Benchmark]
    public bool Verify() => _result.Verify(_graph, e => e.Weight).IsValid;
}

/// <summary>Edmonds-Karp maximum flow across a weighted grid, and the flow and cut checker.</summary>
[MemoryDiagnoser]
public class FlowVerificationBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _graph = null!;
    private MaxFlowResult<int, WeightedEdge> _result = null!;

    [Params(100)]
    public int Side { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateDirected<int, WeightedEdge>(Fixtures.Grid(Side));
        _result = _graph.EdmondsKarpMaxFlow(0, (Side * Side) - 1, e => e.Weight);
    }

    [Benchmark(Baseline = true)]
    public double EdmondsKarp() => _graph.EdmondsKarpMaxFlow(0, (Side * Side) - 1, e => e.Weight).MaxFlow;

    [Benchmark]
    public bool Verify() => _result.Verify(_graph, e => e.Weight).IsValid;
}

/// <summary>Hopcroft-Karp matching of a random bipartite graph, and the matching and König cover checker.</summary>
[MemoryDiagnoser]
public class MatchingVerificationBenchmarks
{
    private UndirectedGraph<int, WeightedEdge> _graph = null!;
    private MatchingResult<int, WeightedEdge> _result = null!;

    [Params(50_000)]
    public int Side { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateUndirected<int, WeightedEdge>(Fixtures.Bipartite(Side, 3));
        _result = _graph.HopcroftKarpMaximumBipartiteMatching(v => v < Side);
    }

    [Benchmark(Baseline = true)]
    public int HopcroftKarp() => _graph.HopcroftKarpMaximumBipartiteMatching(v => v < Side).Size;

    [Benchmark]
    public bool Verify() => _result.Verify(_graph).IsValid;
}

/// <summary>Greedy coloring of a sparse random undirected graph, and the coloring checker.</summary>
[MemoryDiagnoser]
public class ColoringVerificationBenchmarks
{
    private UndirectedGraph<int, WeightedEdge> _graph = null!;
    private Algorithms.Coloring.GraphColoringResult<int> _result = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateUndirected<int, WeightedEdge>(Fixtures.SparseRandomWithoutLoops(Vertices, 4));
        _result = _graph.GreedyColoring();
    }

    [Benchmark(Baseline = true)]
    public int GreedyColoring() => _graph.GreedyColoring().ColorCount;

    [Benchmark]
    public bool Verify() => _result.Verify(_graph).IsValid;
}

/// <summary>The bipartite test of a random bipartite graph, and the side checker.</summary>
[MemoryDiagnoser]
public class BipartitionVerificationBenchmarks
{
    private UndirectedGraph<int, WeightedEdge> _graph = null!;
    private BipartitionResult<int> _result = null!;

    [Params(50_000)]
    public int Side { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateUndirected<int, WeightedEdge>(Fixtures.Bipartite(Side, 3));
        _result = _graph.Bipartition();
    }

    [Benchmark(Baseline = true)]
    public int Bipartition() => _graph.Bipartition().Left.Count;

    [Benchmark]
    public bool Verify() => _result.Verify(_graph).IsValid;
}
