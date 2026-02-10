using System.Globalization;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Cocona;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Graphviz;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Structures;
using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static async Task<int> RunAsync(
        string[] args,
        IGraphToolConsole? console = null,
        IProcessRunner? processRunner = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);

        var toolConsole = console ?? SystemGraphToolConsole.Instance;
        var runner = processRunner ?? new SystemProcessRunner();
        var runtime = new CommandRuntime(toolConsole, runner);

        var builder = CoconaApp.CreateBuilder(args);
        var app = builder.Build();

        app.AddCommand(
                "inspect",
                (string input, bool json = false) => runtime.Inspect(input, json))
            .WithDescription("Summarize graph structure and metadata.");

        app.AddCommand(
                "render",
                (string input, string format = "dot", string? output = null, string graphName = "G", string? vertexLabelKey = null, string? edgeLabelKey = null) =>
                    runtime.RenderAsync(input, format, output, graphName, vertexLabelKey, edgeLabelKey, cancellationToken))
            .WithDescription("Render graph input to DOT, SVG, or PNG.");

        app.AddCommand(
                "convert",
                (string input, string to = "dot", string? output = null, string graphName = "G", string? vertexLabelKey = null, string? edgeLabelKey = null) =>
                    runtime.Convert(input, to, output, graphName, vertexLabelKey, edgeLabelKey))
            .WithDescription("Convert graph input to DOT.");

        app.AddSubCommand(
            "run",
            run =>
            {
                run.AddCommand(
                        "shortest-path",
                        (string input, string source, string target, string algorithm = "dijkstra", string weightKey = "weight", string? heuristicKey = null, bool json = false) =>
                            runtime.RunShortestPath(input, source, target, algorithm, weightKey, heuristicKey, json))
                    .WithDescription("Run shortest-path scenario on graph input.");
            })
            .WithDescription("Run algorithm scenarios.");

        Environment.ExitCode = ExitCodes.Success;
        await app.RunAsync(cancellationToken).ConfigureAwait(false);
        return Environment.ExitCode;
    }

    private static ShortestPathCommandResult ComputeShortestPath(
        DirectedAdjacencyGraph<string, CliEdge> graph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        string source,
        string target,
        string algorithm,
        string weightKey,
        string? heuristicKey)
    {
        static IReadOnlyList<string> CreatePath(IReadOnlyList<string> path) =>
            path.ToArray();

        if (algorithm.Equals("dijkstra", StringComparison.Ordinal))
        {
            var shortestPaths = graph.Dijkstra(source, edge => ReadWeight(edge, weightKey));
            var reachable = shortestPaths.TryGetPath(target, out var path);
            return new ShortestPathCommandResult
            {
                Algorithm = "dijkstra",
                Source = source,
                Target = target,
                Reachable = reachable,
                Distance = reachable ? shortestPaths.GetDistance(target) : null,
                Path = reachable ? CreatePath(path) : Array.Empty<string>()
            };
        }

        if (algorithm.Equals("bellman-ford", StringComparison.Ordinal))
        {
            var shortestPaths = graph.BellmanFord(source, edge => ReadWeight(edge, weightKey));
            var reachable = shortestPaths.TryGetPath(target, out var path);
            return new ShortestPathCommandResult
            {
                Algorithm = "bellman-ford",
                Source = source,
                Target = target,
                Reachable = reachable,
                Distance = reachable ? shortestPaths.GetDistance(target) : null,
                Path = reachable ? CreatePath(path) : Array.Empty<string>(),
                HasNegativeCycle = shortestPaths.HasNegativeCycle,
                NegativeCycleVertices = shortestPaths.NegativeCycleVertices
                    .OrderBy(vertex => vertex, StringComparer.Ordinal)
                    .ToArray()
            };
        }

        if (algorithm.Equals("astar", StringComparison.Ordinal))
        {
            Func<string, double> heuristicSelector = heuristicKey is null
                ? static _ => 0d
                : vertex => ReadHeuristic(vertex, heuristicKey, vertexDataById);

            var shortestPaths = graph.AStar(
                source,
                target,
                edge => ReadWeight(edge, weightKey),
                heuristicSelector);
            var reachable = shortestPaths.TryGetPath(target, out var path);
            return new ShortestPathCommandResult
            {
                Algorithm = "astar",
                Source = source,
                Target = target,
                Reachable = reachable,
                Distance = reachable ? shortestPaths.GetDistance(target) : null,
                Path = reachable ? CreatePath(path) : Array.Empty<string>()
            };
        }

        throw new CliUsageException("Algorithm must be one of: dijkstra, bellman-ford, astar.");
    }

    private static double ReadWeight(CliEdge edge, string weightKey)
    {
        if (!edge.Data.TryGetValue(weightKey, out var rawWeight))
        {
            throw new CliUsageException(
                $"Edge '{edge.Source}' -> '{edge.Target}' is missing required weight key '{weightKey}'.");
        }

        if (!double.TryParse(rawWeight, NumberStyles.Float, CultureInfo.InvariantCulture, out var weight))
        {
            throw new CliUsageException(
                $"Edge '{edge.Source}' -> '{edge.Target}' has non-numeric weight '{rawWeight}' for key '{weightKey}'.");
        }

        if (double.IsNaN(weight) || double.IsInfinity(weight))
        {
            throw new CliUsageException(
                $"Edge '{edge.Source}' -> '{edge.Target}' has non-finite weight '{rawWeight}' for key '{weightKey}'.");
        }

        return weight;
    }

    private static double ReadHeuristic(
        string vertex,
        string heuristicKey,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById)
    {
        if (!vertexDataById.TryGetValue(vertex, out var data))
        {
            throw new CliUsageException($"Vertex '{vertex}' is missing node data.");
        }

        if (!data.TryGetValue(heuristicKey, out var rawHeuristic))
        {
            throw new CliUsageException(
                $"Vertex '{vertex}' is missing heuristic key '{heuristicKey}'.");
        }

        if (!double.TryParse(rawHeuristic, NumberStyles.Float, CultureInfo.InvariantCulture, out var heuristic))
        {
            throw new CliUsageException(
                $"Vertex '{vertex}' has non-numeric heuristic '{rawHeuristic}' for key '{heuristicKey}'.");
        }

        if (double.IsNaN(heuristic) || double.IsInfinity(heuristic))
        {
            throw new CliUsageException(
                $"Vertex '{vertex}' has non-finite heuristic '{rawHeuristic}' for key '{heuristicKey}'.");
        }

        return heuristic;
    }

    private static DirectedAdjacencyGraph<string, CliEdge> AsDirectedGraph(LoadedGraph graph)
    {
        if (graph.IsDirected)
        {
            return graph.DirectedGraph!;
        }

        var directed = Graph.CreateDirected<string, CliEdge>(StringComparer.Ordinal);
        foreach (var vertex in graph.Vertices)
        {
            directed.AddVertex(vertex);
        }

        foreach (var edge in graph.Edges)
        {
            directed.AddEdge(new CliEdge(edge.Source, edge.Target, edge.Data));
            if (!string.Equals(edge.Source, edge.Target, StringComparison.Ordinal))
            {
                directed.AddEdge(new CliEdge(edge.Target, edge.Source, edge.Data));
            }
        }

        return directed;
    }

    private static async Task<int> RenderWithGraphvizAsync(
        string dot,
        string outputPath,
        string format,
        IProcessRunner processRunner,
        IGraphToolConsole console,
        CancellationToken cancellationToken)
    {
        var tempDotPath = Path.Combine(Path.GetTempPath(), $"graph-tool-{Guid.NewGuid():N}.dot");

        try
        {
            WriteTextFile(tempDotPath, dot);

            ProcessRunResult result;
            try
            {
                result = await processRunner.RunAsync(
                        "dot",
                        [$"-T{format}", tempDotPath, "-o", outputPath],
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (FileNotFoundException)
            {
                console.WriteErrorLine(
                    "Graphviz 'dot' executable was not found. Install Graphviz and ensure 'dot' is available on PATH.");
                return ExitCodes.DependencyMissing;
            }

            if (result.ExitCode != 0)
            {
                console.WriteErrorLine($"Graphviz failed with exit code {result.ExitCode}.");
                if (!string.IsNullOrWhiteSpace(result.StandardError))
                {
                    console.WriteErrorLine(result.StandardError.Trim());
                }

                return ExitCodes.RuntimeError;
            }

            console.WriteLine($"Wrote '{Path.GetFullPath(outputPath)}'.");
            return ExitCodes.Success;
        }
        finally
        {
            TryDeleteFile(tempDotPath);
        }
    }

    private static string WriteDot(
        LoadedGraph graph,
        string graphName,
        string? vertexLabelKey,
        string? edgeLabelKey)
    {
        var options = new DotWriteOptions<string, CliEdge>
        {
            GraphName = graphName,
            VertexLabelSelector = CreateVertexLabelSelector(graph.VertexDataById, vertexLabelKey),
            EdgeLabelSelector = CreateEdgeLabelSelector(edgeLabelKey)
        };

        return graph.IsDirected
            ? DotSerializer.WriteDirected(graph.DirectedGraph!, vertex => vertex, options)
            : DotSerializer.WriteUndirected(graph.UndirectedGraph!, vertex => vertex, options);
    }

    private static Func<string, string?>? CreateVertexLabelSelector(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        string? vertexLabelKey)
    {
        if (vertexLabelKey is null)
        {
            return null;
        }

        return vertex =>
            vertexDataById.TryGetValue(vertex, out var data) &&
            data.TryGetValue(vertexLabelKey, out var value)
                ? value
                : null;
    }

    private static Func<CliEdge, string?>? CreateEdgeLabelSelector(string? edgeLabelKey)
    {
        if (edgeLabelKey is null)
        {
            return null;
        }

        return edge => edge.Data.TryGetValue(edgeLabelKey, out var value) ? value : null;
    }

    private static LoadedGraph LoadGraph(string inputPath)
    {
        if (string.IsNullOrWhiteSpace(inputPath))
        {
            throw new CliUsageException("Option '--input' must be a non-empty path.");
        }

        var fullPath = Path.GetFullPath(inputPath);
        if (!File.Exists(fullPath))
        {
            throw new CliUsageException($"Input file was not found: {fullPath}");
        }

        var input = File.ReadAllText(fullPath);
        var inputFormat = DetectInputFormat(fullPath, input);
        return inputFormat switch
        {
            InputFormat.GraphMl => LoadGraphFromGraphMl(input),
            InputFormat.Dot => LoadGraphFromDot(input),
            InputFormat.Gml => LoadGraphFromGml(input),
            _ => throw new NotSupportedException($"Input format '{inputFormat}' is not supported.")
        };
    }

    private static string DetectEdgeDefault(string graphMl)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(graphMl, LoadOptions.None);
        }
        catch (XmlException exception)
        {
            throw new FormatException("GraphML is not valid XML.", exception);
        }

        var root = document.Root;
        if (root is null || !string.Equals(root.Name.LocalName, "graphml", StringComparison.Ordinal))
        {
            throw new FormatException("GraphML root element is missing or invalid.");
        }

        var graphElements = root.Elements().Where(element => element.Name.LocalName == "graph").ToArray();
        if (graphElements.Length != 1)
        {
            throw new NotSupportedException("Exactly one <graph> element is supported.");
        }

        var edgeDefault = (string?)graphElements[0].Attribute("edgedefault");
        if (string.IsNullOrWhiteSpace(edgeDefault))
        {
            throw new FormatException("Graph edge default is required.");
        }

        if (edgeDefault.Equals("directed", StringComparison.OrdinalIgnoreCase))
        {
            return "directed";
        }

        if (edgeDefault.Equals("undirected", StringComparison.OrdinalIgnoreCase))
        {
            return "undirected";
        }

        throw new NotSupportedException($"Graph edge default '{edgeDefault}' is not supported.");
    }

    private static IReadOnlyDictionary<string, string> CopyData(
        IReadOnlyDictionary<string, string> data)
    {
        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in data)
        {
            copy[pair.Key] = pair.Value;
        }

        return copy;
    }

    private static Dictionary<string, string> ToOrderedDictionary(
        IReadOnlyDictionary<string, string> values)
    {
        var ordered = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            ordered[pair.Key] = pair.Value;
        }

        return ordered;
    }

    private static void WriteTextFile(string path, string content)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new CliUsageException("Option '--output' must be a non-empty path.");
        }

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(fullPath, content);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static bool IsSupportedRenderFormat(string format) =>
        format.Equals("dot", StringComparison.OrdinalIgnoreCase) ||
        format.Equals("svg", StringComparison.OrdinalIgnoreCase) ||
        format.Equals("png", StringComparison.OrdinalIgnoreCase);

    private sealed class CommandRuntime(IGraphToolConsole console, IProcessRunner processRunner)
    {
        private readonly IGraphToolConsole _console = console;
        private readonly IProcessRunner _processRunner = processRunner;

        public int Inspect(string input, bool json) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);

                if (json)
                {
                    var payload = new
                    {
                        isDirected = graph.IsDirected,
                        vertexCount = graph.VertexCount,
                        edgeCount = graph.EdgeCount,
                        dataKeys = graph.DataKeys
                            .OrderBy(key => key.Id, StringComparer.Ordinal)
                            .Select(key => new
                            {
                                id = key.Id,
                                target = key.Target.ToString().ToLowerInvariant(),
                                attributeName = key.AttributeName,
                                attributeType = key.AttributeType
                            })
                            .ToArray(),
                        graphData = ToOrderedDictionary(graph.GraphData)
                    };

                    _console.WriteLine(JsonSerializer.Serialize(payload, JsonOptions));
                    return ExitCodes.Success;
                }

                _console.WriteLine($"isDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"vertices: {graph.VertexCount}");
                _console.WriteLine($"edges: {graph.EdgeCount}");
                _console.WriteLine($"dataKeys: {graph.DataKeys.Count}");
                _console.WriteLine($"graphData: {graph.GraphData.Count}");

                return ExitCodes.Success;
            });

        public Task<int> RenderAsync(
            string input,
            string format,
            string? output,
            string graphName,
            string? vertexLabelKey,
            string? edgeLabelKey,
            CancellationToken cancellationToken) =>
            ExecuteCommonAsync(async () =>
            {
                if (!IsSupportedRenderFormat(format))
                {
                    throw new CliUsageException("Render format must be one of: dot, svg, png.");
                }

                var graph = LoadGraph(input);
                var dot = WriteDot(graph, graphName, vertexLabelKey, edgeLabelKey);
                var outputPath = output ?? Path.ChangeExtension(input, format);

                if (format.Equals("dot", StringComparison.OrdinalIgnoreCase))
                {
                    WriteTextFile(outputPath, dot);
                    _console.WriteLine($"Wrote '{Path.GetFullPath(outputPath)}'.");
                    return ExitCodes.Success;
                }

                return await RenderWithGraphvizAsync(
                        dot,
                        outputPath,
                        format,
                        _processRunner,
                        _console,
                        cancellationToken)
                    .ConfigureAwait(false);
            });

        public int Convert(
            string input,
            string to,
            string? output,
            string graphName,
            string? vertexLabelKey,
            string? edgeLabelKey) =>
            ExecuteCommon(() =>
            {
                if (!to.Equals("dot", StringComparison.OrdinalIgnoreCase))
                {
                    throw new CliUsageException("Only conversion to DOT is supported in this version.");
                }

                var graph = LoadGraph(input);
                var dot = WriteDot(graph, graphName, vertexLabelKey, edgeLabelKey);
                var outputPath = output ?? Path.ChangeExtension(input, "dot");

                WriteTextFile(outputPath, dot);
                _console.WriteLine($"Wrote '{Path.GetFullPath(outputPath)}'.");
                return ExitCodes.Success;
            });

        public int RunShortestPath(
            string input,
            string source,
            string target,
            string algorithm,
            string weightKey,
            string? heuristicKey,
            bool json)
        {
            try
            {
                var graph = LoadGraph(input);
                var directedGraph = AsDirectedGraph(graph);

                if (!directedGraph.ContainsVertex(source))
                {
                    _console.WriteErrorLine($"Source vertex '{source}' was not found.");
                    return ExitCodes.AlgorithmError;
                }

                if (!directedGraph.ContainsVertex(target))
                {
                    _console.WriteErrorLine($"Target vertex '{target}' was not found.");
                    return ExitCodes.AlgorithmError;
                }

                try
                {
                    var result = ComputeShortestPath(
                        directedGraph,
                        graph.VertexDataById,
                        source,
                        target,
                        algorithm.ToLowerInvariant(),
                        weightKey,
                        heuristicKey);

                    if (json)
                    {
                        _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    }
                    else
                    {
                        _console.WriteLine($"algorithm: {result.Algorithm}");
                        _console.WriteLine($"inputDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                        _console.WriteLine($"source: {result.Source}");
                        _console.WriteLine($"target: {result.Target}");
                        _console.WriteLine($"reachable: {result.Reachable.ToString().ToLowerInvariant()}");
                        if (result.Reachable)
                        {
                            _console.WriteLine($"distance: {result.Distance!.Value.ToString("R", CultureInfo.InvariantCulture)}");
                            _console.WriteLine($"path: {string.Join(" -> ", result.Path)}");
                        }

                        if (result.HasNegativeCycle)
                        {
                            _console.WriteLine("hasNegativeCycle: true");
                            _console.WriteLine($"negativeCycleVertices: {string.Join(", ", result.NegativeCycleVertices)}");
                        }
                    }

                    return ExitCodes.Success;
                }
                catch (CliUsageException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.AlgorithmError;
                }
                catch (ArgumentOutOfRangeException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.AlgorithmError;
                }
                catch (ArgumentException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.AlgorithmError;
                }
                catch (InvalidOperationException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.AlgorithmError;
                }
            }
            catch (CliUsageException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.UsageError;
            }
            catch (FormatException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.GraphParseError;
            }
            catch (NotSupportedException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.GraphParseError;
            }
            catch (IOException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.IoError;
            }
            catch (UnauthorizedAccessException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.IoError;
            }
        }

        private int ExecuteCommon(Func<int> execute)
        {
            try
            {
                return execute();
            }
            catch (CliUsageException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.UsageError;
            }
            catch (FormatException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.GraphParseError;
            }
            catch (NotSupportedException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.GraphParseError;
            }
            catch (IOException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.IoError;
            }
            catch (UnauthorizedAccessException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.IoError;
            }
        }

        private async Task<int> ExecuteCommonAsync(Func<Task<int>> execute)
        {
            try
            {
                return await execute().ConfigureAwait(false);
            }
            catch (CliUsageException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.UsageError;
            }
            catch (FormatException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.GraphParseError;
            }
            catch (NotSupportedException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.GraphParseError;
            }
            catch (IOException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.IoError;
            }
            catch (UnauthorizedAccessException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.IoError;
            }
        }
    }

    private sealed class CliUsageException(string message) : Exception(message);

    private sealed class LoadedGraph
    {
        private LoadedGraph(
            bool isDirected,
            DirectedAdjacencyGraph<string, CliEdge>? directedGraph,
            UndirectedGraph<string, CliEdge>? undirectedGraph,
            IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
            IReadOnlyList<GraphMlDataKey> dataKeys,
            IReadOnlyDictionary<string, string> graphData)
        {
            IsDirected = isDirected;
            DirectedGraph = directedGraph;
            UndirectedGraph = undirectedGraph;
            VertexDataById = vertexDataById;
            DataKeys = dataKeys;
            GraphData = CopyData(graphData);
        }

        public bool IsDirected { get; }

        public DirectedAdjacencyGraph<string, CliEdge>? DirectedGraph { get; }

        public UndirectedGraph<string, CliEdge>? UndirectedGraph { get; }

        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> VertexDataById { get; }

        public IReadOnlyList<GraphMlDataKey> DataKeys { get; }

        public IReadOnlyDictionary<string, string> GraphData { get; }

        public int VertexCount => IsDirected ? DirectedGraph!.VertexCount : UndirectedGraph!.VertexCount;

        public int EdgeCount => IsDirected ? DirectedGraph!.EdgeCount : UndirectedGraph!.EdgeCount;

        public IEnumerable<string> Vertices => IsDirected ? DirectedGraph!.Vertices : UndirectedGraph!.Vertices;

        public IEnumerable<CliEdge> Edges => IsDirected ? DirectedGraph!.Edges : UndirectedGraph!.Edges;

        public static LoadedGraph ForDirected(
            DirectedAdjacencyGraph<string, CliEdge> graph,
            IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
            IReadOnlyList<GraphMlDataKey> dataKeys,
            IReadOnlyDictionary<string, string> graphData) =>
            new(
                isDirected: true,
                graph,
                undirectedGraph: null,
                vertexDataById,
                dataKeys,
                graphData);

        public static LoadedGraph ForUndirected(
            UndirectedGraph<string, CliEdge> graph,
            IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
            IReadOnlyList<GraphMlDataKey> dataKeys,
            IReadOnlyDictionary<string, string> graphData) =>
            new(
                isDirected: false,
                directedGraph: null,
                graph,
                vertexDataById,
                dataKeys,
                graphData);
    }

    private sealed class CliEdge(
        string source,
        string target,
        IReadOnlyDictionary<string, string> data) : IEdge<string>
    {
        public string Source { get; } = source;

        public string Target { get; } = target;

        public IReadOnlyDictionary<string, string> Data { get; } = data;
    }

    private sealed class ShortestPathCommandResult
    {
        public required string Algorithm { get; init; }

        public required string Source { get; init; }

        public required string Target { get; init; }

        public required bool Reachable { get; init; }

        public double? Distance { get; init; }

        public required IReadOnlyList<string> Path { get; init; }

        public bool HasNegativeCycle { get; init; }

        public IReadOnlyList<string> NegativeCycleVertices { get; init; } = Array.Empty<string>();
    }

    private static class ExitCodes
    {
        public const int Success = 0;
        public const int UsageError = 1;
        public const int IoError = 2;
        public const int GraphParseError = 3;
        public const int AlgorithmError = 4;
        public const int DependencyMissing = 5;
        public const int RuntimeError = 6;
    }
}
