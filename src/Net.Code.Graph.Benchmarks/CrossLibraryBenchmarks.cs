using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using Net.Code.Graph.Algorithms.Ranking;

namespace Net.Code.Graph.Benchmarks;

/// <summary>
/// The .NET side of the cross-library comparison: the four tasks of <c>CrossLibrary/run_python.py</c> on the same
/// graphs, written by <c>CrossLibrary/prepare.py</c> into the folder named by the environment variable
/// <c>CROSSLIB_DATA</c>. Building the graph is not measured. The largest graph needs about 6 GB of memory.
/// </summary>
[MemoryDiagnoser]
public class CrossLibraryBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _graph = null!;

    [Params("roadNet-PA", "web-Google", "GAP-road", "Kron-21", "Urand-21")]
    public string Dataset { get; set; } = "";

    [GlobalSetup]
    public void Setup()
    {
        var folder = Environment.GetEnvironmentVariable("CROSSLIB_DATA")
            ?? throw new InvalidOperationException("Set CROSSLIB_DATA to the folder written by CrossLibrary/prepare.py.");
        using var file = File.OpenRead(Path.Combine(folder, Dataset + ".graph"));
        var counts = Read<long>(file, 2);
        var (vertexCount, edgeCount) = (checked((int)counts[0]), checked((int)counts[1]));
        var sources = Read<int>(file, edgeCount);
        var targets = Read<int>(file, edgeCount);
        var weights = Read<double>(file, edgeCount);
        _graph = new DirectedAdjacencyGraph<int, WeightedEdge>(vertexCount, edgeCount);
        for (var v = 0; v < vertexCount; v++)
        {
            _graph.AddVertex(v);
        }

        for (var e = 0; e < edgeCount; e++)
        {
            _graph.AddEdge(new WeightedEdge(sources[e], targets[e], weights[e]));
        }

        // The numbers run_python.py prints for the other libraries.
        Console.WriteLine($"{Dataset}, Net.Code.Graph: ({_graph.BreadthFirst(0).VisitOrder.Count}, {_graph.Dijkstra(0, e => e.Weight).Distances.Values.Sum()}, {Scc()})");
    }

    private static T[] Read<T>(Stream file, int count)
        where T : unmanaged
    {
        // A span of bytes holds at most 2 GB, so large arrays are read in parts.
        var values = new T[count];
        for (var at = 0; at < count; at += 1 << 20)
        {
            file.ReadExactly(MemoryMarshal.AsBytes(values.AsSpan(at, Math.Min(1 << 20, count - at))));
        }

        return values;
    }

    [Benchmark]
    public object Bfs() => _graph.BreadthFirst(0);

    [Benchmark]
    public object Dijkstra() => _graph.Dijkstra(0, e => e.Weight);

    [Benchmark]
    public int Scc() => _graph.StronglyConnectedComponents().Components.Count;

    [Benchmark]
    public object PageRank() => _graph.PageRank(new PageRankOptions<int> { DampingFactor = 0.85, Tolerance = 1e-6 });
}
