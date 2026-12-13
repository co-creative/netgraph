using BenchmarkDotNet.Attributes;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.Benchmarks;

/// <summary>
/// Sequential against parallel distance metrics on sparse random undirected graphs of growing size; the smallest size
/// at which the parallel run is faster sets <c>MeasurementCore.ParallelThreshold</c>.
/// </summary>
[MemoryDiagnoser]
public class DistanceMetricsThresholdBenchmarks
{
    private Topology<int, WeightedEdge> _topology = null!;

    [Params(16, 32, 64, 128, 256, 512)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup() =>
        _topology = Topology<int, WeightedEdge>.Of(Graph.CreateUndirected<int, WeightedEdge>(Fixtures.SparseRandom(Vertices, 4)));

    [Benchmark(Baseline = true)]
    public double Sequential() => GraphMeasurementExtensions.DistanceMetrics(_topology, e => e.Weight, default, parallel: false).Diameter;

    [Benchmark]
    public double Parallel() => GraphMeasurementExtensions.DistanceMetrics(_topology, e => e.Weight, default, parallel: true).Diameter;
}

/// <summary>
/// Sequential against parallel closeness and betweenness on sparse random directed graphs of growing size; sets
/// <c>RankingCore.CentralityParallelThreshold</c>.
/// </summary>
[MemoryDiagnoser]
public class CentralityThresholdBenchmarks
{
    private Topology<int, WeightedEdge> _topology = null!;

    [Params(16, 32, 64, 128, 256, 512)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup() =>
        _topology = Topology<int, WeightedEdge>.Of(Graph.CreateDirected<int, WeightedEdge>(Fixtures.SparseRandom(Vertices, 4)));

    [Benchmark(Baseline = true)]
    public object Sequential() => RankingExtensions.CentralityMetrics(_topology, default, parallel: false);

    [Benchmark]
    public object Parallel() => RankingExtensions.CentralityMetrics(_topology, default, parallel: true);
}

/// <summary>
/// Sequential against parallel PageRank on sparse random directed graphs with four edges per vertex; sets
/// <c>RankingCore.PageRankParallelThreshold</c>, which counts vertices plus edges.
/// </summary>
[MemoryDiagnoser]
public class PageRankThresholdBenchmarks
{
    private Topology<int, WeightedEdge> _topology = null!;

    [Params(1_000, 4_000, 8_000, 16_000, 64_000)]
    public int Vertices { get; set; }

    [GlobalSetup]
    public void Setup() =>
        _topology = Topology<int, WeightedEdge>.Of(Graph.CreateDirected<int, WeightedEdge>(Fixtures.SparseRandom(Vertices, 4)));

    [Benchmark(Baseline = true)]
    public int Sequential() => RankingExtensions.PageRank<int, WeightedEdge>(_topology, null, default, parallel: false).IterationCount;

    [Benchmark]
    public int Parallel() => RankingExtensions.PageRank<int, WeightedEdge>(_topology, null, default, parallel: true).IterationCount;
}
