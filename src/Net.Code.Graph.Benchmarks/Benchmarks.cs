using BenchmarkDotNet.Attributes;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Traversal;
using Net.Code.Graph.Structures;
using QuikGraph;
using QuikGraph.Algorithms;
using QuikGraph.Algorithms.Search;

namespace Net.Code.Graph.Benchmarks;

/// <summary>Building a directed graph from an edge list.</summary>
[MemoryDiagnoser]
public class BuildBenchmarks
{
    private WeightedEdge[] _edges = [];

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup() => _edges = Fixtures.SparseRandom(Vertices, 4);

    [Benchmark(Baseline = true)]
    public object QuikGraph_Build()
    {
        var graph = new AdjacencyGraph<int, WeightedEdge>();
        graph.AddVerticesAndEdgeRange(_edges);
        return graph;
    }

    [Benchmark]
    public object NetCodeGraph_Build() => Graph.CreateDirected<int, WeightedEdge>(_edges);

    /// <summary>The same build with vertex and edge capacity reserved up front, to isolate growth cost.</summary>
    [Benchmark]
    public object NetCodeGraph_BuildPresized()
    {
        var graph = new DirectedAdjacencyGraph<int, WeightedEdge>(Vertices, _edges.Length);
        graph.AddEdges(_edges);
        return graph;
    }

    /// <summary>An empty graph with the same capacity reserved: the storage itself, without adding anything.</summary>
    [Benchmark]
    public object NetCodeGraph_ReserveOnly() => new DirectedAdjacencyGraph<int, WeightedEdge>(Vertices, _edges.Length);

    /// <summary>Only the argument checks that <c>AddEdge</c> runs on every edge, with the same generic constraints.</summary>
    [Benchmark]
    public object NetCodeGraph_AddEdgeChecksOnly()
    {
        RunAddEdgeChecks<int, WeightedEdge>(_edges);
        return _edges;
    }

    private static void RunAddEdgeChecks<TVertex, TEdge>(IEnumerable<TEdge> edges)
        where TVertex : notnull
        where TEdge : Abstractions.IEdge<TVertex>
    {
        foreach (var edge in edges)
        {
            ArgumentNullException.ThrowIfNull(edge);
            ArgumentNullException.ThrowIfNull(edge.Source, nameof(edge));
            ArgumentNullException.ThrowIfNull(edge.Target, nameof(edge));
        }
    }
}

/// <summary>Breadth- and depth-first traversal of a whole sparse random graph.</summary>
[MemoryDiagnoser]
public class TraversalBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _ncg = null!;
    private AdjacencyGraph<int, WeightedEdge> _quik = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var edges = Fixtures.SparseRandom(Vertices, 4);
        _ncg = Graph.CreateDirected<int, WeightedEdge>(edges);
        _quik = new AdjacencyGraph<int, WeightedEdge>();
        _quik.AddVerticesAndEdgeRange(edges);
    }

    [Benchmark(Baseline = true)]
    public object QuikGraph_Bfs()
    {
        var bfs = new BreadthFirstSearchAlgorithm<int, WeightedEdge>(_quik);
        bfs.Compute(0);
        return bfs;
    }

    [Benchmark]
    public object NetCodeGraph_Bfs() => _ncg.BreadthFirst(0);

    [Benchmark]
    public object QuikGraph_Dfs()
    {
        var dfs = new DepthFirstSearchAlgorithm<int, WeightedEdge>(_quik);
        dfs.Compute(0);
        return dfs;
    }

    [Benchmark]
    public object NetCodeGraph_Dfs() => _ncg.DepthFirst(0);
}

/// <summary>Single-source shortest paths on a sparse random graph with real-valued weights.</summary>
[MemoryDiagnoser]
public class DijkstraBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _ncg = null!;
    private AdjacencyGraph<int, WeightedEdge> _quik = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var edges = Fixtures.SparseRandom(Vertices, 4);
        _ncg = Graph.CreateDirected<int, WeightedEdge>(edges);
        _quik = new AdjacencyGraph<int, WeightedEdge>();
        _quik.AddVerticesAndEdgeRange(edges);
    }

    [Benchmark(Baseline = true)]
    public object QuikGraph_Dijkstra()
    {
        var paths = _quik.ShortestPathsDijkstra(e => e.Weight, 0);
        paths(Vertices / 2, out var path);
        return path!;
    }

    [Benchmark]
    public object NetCodeGraph_Dijkstra()
    {
        return _ncg.Dijkstra(0, e => e.Weight).PathTo(Vertices / 2)!;
    }
}

/// <summary>Point-to-point search on a weighted grid, where A* and small-integer queues shine.</summary>
[MemoryDiagnoser]
public class GridBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _ncg = null!;
    private AdjacencyGraph<int, WeightedEdge> _quik = null!;
    private int _goal;

    [Params(300)]
    public int Side { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var edges = Fixtures.Grid(Side);
        _ncg = Graph.CreateDirected<int, WeightedEdge>(edges);
        _quik = new AdjacencyGraph<int, WeightedEdge>();
        _quik.AddVerticesAndEdgeRange(edges);
        _goal = (Side * Side) - 1;
    }

    private double Manhattan(int v) => Math.Abs((v % Side) - (Side - 1)) + Math.Abs((v / Side) - (Side - 1));

    [Benchmark(Baseline = true)]
    public object QuikGraph_Dijkstra()
    {
        var paths = _quik.ShortestPathsDijkstra(e => e.Weight, 0);
        paths(_goal, out var path);
        return path!;
    }

    [Benchmark]
    public object NetCodeGraph_Dijkstra()
    {
        return _ncg.Dijkstra(0, e => e.Weight).PathTo(_goal)!;
    }

    [Benchmark]
    public object QuikGraph_AStar()
    {
        var paths = _quik.ShortestPathsAStar(e => e.Weight, Manhattan, 0);
        paths(_goal, out var path);
        return path!;
    }

    [Benchmark]
    public object NetCodeGraph_AStar()
    {
        return _ncg.AStar(0, _goal, e => e.Weight, Manhattan).PathTo(_goal)!;
    }

    /// <summary>Point-to-point Dijkstra that stops at the goal (QuikGraph has no equivalent).</summary>
    [Benchmark]
    public object NetCodeGraph_ShortestPath() => _ncg.ShortestPath(0, _goal, e => e.Weight)!;

    /// <summary>The same grid searched without building a graph, neighbours returned as an enumerable.</summary>
    [Benchmark]
    public object NetCodeGraph_ImplicitDijkstraEnumerable() =>
        Search.Dijkstra<int, double>(0, EnumerateNeighbors, isTarget: v => v == _goal).Path;

    private IEnumerable<(int Node, double Cost)> EnumerateNeighbors(int v)
    {
        int x = v % Side, y = v / Side;
        if (x + 1 < Side)
        {
            yield return (v + 1, Fixtures.CellWeight(x + 1, y));
        }

        if (y + 1 < Side)
        {
            yield return (v + Side, Fixtures.CellWeight(x, y + 1));
        }

        if (x > 0)
        {
            yield return (v - 1, Fixtures.CellWeight(x - 1, y));
        }

        if (y > 0)
        {
            yield return (v - Side, Fixtures.CellWeight(x, y - 1));
        }
    }

    /// <summary>The same grid searched without building a graph: neighbours written into a span.</summary>
    [Benchmark]
    public object NetCodeGraph_ImplicitDijkstra() =>
        Search.Dijkstra<int, double>(0, WriteNeighbors, maxDegree: 4, isTarget: v => v == _goal).Path;

    /// <summary>Implicit search with a dense index instead of hashing.</summary>
    [Benchmark]
    public object NetCodeGraph_ImplicitDijkstraDense() =>
        Search.Dijkstra<int, double>(
            0,
            WriteNeighbors,
            maxDegree: 4,
            isTarget: v => v == _goal,
            options: new SearchOptions<int> { DenseIndex = static v => v, DenseSize = Side * Side }).Path;

    private int WriteNeighbors(int v, Span<(int Node, double Cost)> destination)
    {
        int x = v % Side, y = v / Side, count = 0;
        if (x + 1 < Side)
        {
            destination[count++] = (v + 1, Fixtures.CellWeight(x + 1, y));
        }

        if (y + 1 < Side)
        {
            destination[count++] = (v + Side, Fixtures.CellWeight(x, y + 1));
        }

        if (x > 0)
        {
            destination[count++] = (v - 1, Fixtures.CellWeight(x - 1, y));
        }

        if (y > 0)
        {
            destination[count++] = (v - Side, Fixtures.CellWeight(x, y - 1));
        }

        return count;
    }
}

/// <summary>Strongly connected components and topological sort.</summary>
[MemoryDiagnoser]
public class StructureBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _ncg = null!;
    private AdjacencyGraph<int, WeightedEdge> _quik = null!;
    private DirectedAdjacencyGraph<int, WeightedEdge> _ncgDag = null!;
    private AdjacencyGraph<int, WeightedEdge> _quikDag = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var edges = Fixtures.SparseRandom(Vertices, 4);
        _ncg = Graph.CreateDirected<int, WeightedEdge>(edges);
        _quik = new AdjacencyGraph<int, WeightedEdge>();
        _quik.AddVerticesAndEdgeRange(edges);

        var dag = Fixtures.RandomDag(Vertices, 4);
        _ncgDag = Graph.CreateDirected<int, WeightedEdge>(dag);
        _quikDag = new AdjacencyGraph<int, WeightedEdge>();
        _quikDag.AddVerticesAndEdgeRange(dag);
    }

    [Benchmark(Baseline = true)]
    public int QuikGraph_Scc() => _quik.StronglyConnectedComponents(new Dictionary<int, int>(Vertices));

    [Benchmark]
    public int NetCodeGraph_Scc() => _ncg.StronglyConnectedComponents().Components.Count;

    [Benchmark]
    public object QuikGraph_TopologicalSort() => _quikDag.TopologicalSort().ToList();

    [Benchmark]
    public object NetCodeGraph_TopologicalSort() => _ncgDag.TopologicalSort();
}

/// <summary>Minimum spanning forest on a sparse random undirected graph.</summary>
[MemoryDiagnoser]
public class SpanningTreeBenchmarks
{
    private Structures.UndirectedGraph<int, WeightedEdge> _ncg = null!;
    private QuikGraph.UndirectedGraph<int, WeightedEdge> _quik = null!;

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var edges = Fixtures.SparseRandom(Vertices, 4);
        _ncg = Graph.CreateUndirected<int, WeightedEdge>(edges);
        _quik = new QuikGraph.UndirectedGraph<int, WeightedEdge>();
        _quik.AddVerticesAndEdgeRange(edges);
    }

    [Benchmark(Baseline = true)]
    public object QuikGraph_Kruskal() => _quik.MinimumSpanningTreeKruskal(e => e.Weight).ToList();

    [Benchmark]
    public object NetCodeGraph_Kruskal() => _ncg.KruskalMinimumSpanningForest(e => e.Weight);

    [Benchmark]
    public object QuikGraph_Prim() => _quik.MinimumSpanningTreePrim(e => e.Weight).ToList();

    [Benchmark]
    public object NetCodeGraph_Prim() => _ncg.PrimMinimumSpanningForest(e => e.Weight);
}

/// <summary>
/// End to end, nothing cached: build the graph from edges, then run one search. This is the honest comparison for a
/// single query, because the library's adjacency snapshot is built inside the measured time.
/// </summary>
[MemoryDiagnoser]
public class ColdStartBenchmarks
{
    private WeightedEdge[] _edges = [];

    [Params(100_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup() => _edges = Fixtures.SparseRandom(Vertices, 4);

    [Benchmark(Baseline = true)]
    public object QuikGraph_BuildAndDijkstra()
    {
        var graph = new AdjacencyGraph<int, WeightedEdge>();
        graph.AddVerticesAndEdgeRange(_edges);
        var paths = graph.ShortestPathsDijkstra(e => e.Weight, 0);
        paths(Vertices / 2, out var path);
        return path!;
    }

    [Benchmark]
    public object NetCodeGraph_BuildAndDijkstra() =>
        Graph.CreateDirected<int, WeightedEdge>(_edges).Dijkstra(0, e => e.Weight).PathTo(Vertices / 2)!;

    [Benchmark]
    public object QuikGraph_BuildAndBfs()
    {
        var graph = new AdjacencyGraph<int, WeightedEdge>();
        graph.AddVerticesAndEdgeRange(_edges);
        var bfs = new BreadthFirstSearchAlgorithm<int, WeightedEdge>(graph);
        bfs.Compute(0);
        return bfs;
    }

    [Benchmark]
    public object NetCodeGraph_BuildAndBfs() => Graph.CreateDirected<int, WeightedEdge>(_edges).BreadthFirst(0);
}
