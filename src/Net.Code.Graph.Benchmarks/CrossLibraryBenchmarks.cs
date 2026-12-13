using BenchmarkDotNet.Attributes;
using Net.Code.Graph.Algorithms.Ranking;

namespace Net.Code.Graph.Benchmarks;

/// <summary>
/// The .NET side of the cross-library comparison: the four tasks of <c>CrossLibrary/run_python.py</c> on the same
/// SNAP edge lists, written by <c>CrossLibrary/prepare.py</c> into the folder named by the environment variable
/// <c>CROSSLIB_DATA</c>. Building the graph is not measured.
/// </summary>
[MemoryDiagnoser]
public class CrossLibraryBenchmarks
{
    private DirectedAdjacencyGraph<int, WeightedEdge> _graph = null!;

    [Params("roadNet-PA", "web-Google")]
    public string Dataset { get; set; } = "";

    [GlobalSetup]
    public void Setup()
    {
        var folder = Environment.GetEnvironmentVariable("CROSSLIB_DATA")
            ?? throw new InvalidOperationException("Set CROSSLIB_DATA to the folder written by CrossLibrary/prepare.py.");
        using var reader = new StreamReader(Path.Combine(folder, Dataset + ".edges"));
        var header = reader.ReadLine()!.Split(' ');
        var vertexCount = int.Parse(header[0], System.Globalization.CultureInfo.InvariantCulture);
        var edgeCount = int.Parse(header[1], System.Globalization.CultureInfo.InvariantCulture);
        _graph = new DirectedAdjacencyGraph<int, WeightedEdge>(vertexCount, edgeCount);
        for (var v = 0; v < vertexCount; v++)
        {
            _graph.AddVertex(v);
        }

        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split(' ');
            _graph.AddEdge(new WeightedEdge(
                int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture)));
        }

        _ = _graph.BreadthFirst(0);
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
