using BenchmarkDotNet.Attributes;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.Benchmarks;

/// <summary>
/// All-pairs shortest paths, sequential against parallel, to choose the all-pairs thresholds in <see cref="Parallelism"/>.
/// </summary>
public class AllPairsBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _graph = null!;

    [Params(32, 64, 128, 256)]
    public int Vertices { get; set; }

    [Params(false, true)]
    public bool Parallel { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _graph = Graph.CreateDirected<int, WeightedEdge>(Fixtures.SparseRandom(Vertices, 4));
        Parallelism.FloydWarshallVertexThreshold = Parallelism.JohnsonVertexThreshold = Parallel ? 0 : int.MaxValue;
    }

    [Benchmark]
    public object FloydWarshall() => _graph.FloydWarshall(e => e.Weight);

    [Benchmark]
    public object Johnson() => _graph.Johnson(e => e.Weight);
}
