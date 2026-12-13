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
