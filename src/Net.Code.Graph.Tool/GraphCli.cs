using System.Globalization;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Graphviz;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Structures;
using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.Tool;

internal static class GraphCli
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

        if (args.Length == 0 || IsHelpToken(args[0]))
        {
            WriteRootHelp(toolConsole);
            return ExitCodes.Success;
        }

        var command = args[0];
        var commandArgs = args[1..];

        try
        {
            if (command.Equals("inspect", StringComparison.OrdinalIgnoreCase))
            {
                return HandleInspect(commandArgs, toolConsole);
            }

            if (command.Equals("render", StringComparison.OrdinalIgnoreCase))
            {
                return await HandleRenderAsync(commandArgs, toolConsole, runner, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (command.Equals("convert", StringComparison.OrdinalIgnoreCase))
            {
                return HandleConvert(commandArgs, toolConsole);
            }

            if (command.Equals("run", StringComparison.OrdinalIgnoreCase))
            {
                return HandleRun(commandArgs, toolConsole);
            }

            toolConsole.WriteErrorLine($"Unknown command '{command}'.");
            WriteRootHelp(toolConsole);
            return ExitCodes.UsageError;
        }
        catch (CliUsageException exception)
        {
            toolConsole.WriteErrorLine(exception.Message);
            return ExitCodes.UsageError;
        }
        catch (FormatException exception)
        {
            toolConsole.WriteErrorLine(exception.Message);
            return ExitCodes.GraphParseError;
        }
        catch (NotSupportedException exception)
        {
            toolConsole.WriteErrorLine(exception.Message);
            return ExitCodes.GraphParseError;
        }
        catch (IOException exception)
        {
            toolConsole.WriteErrorLine(exception.Message);
            return ExitCodes.IoError;
        }
        catch (UnauthorizedAccessException exception)
        {
            toolConsole.WriteErrorLine(exception.Message);
            return ExitCodes.IoError;
        }
    }

    private static int HandleInspect(
        IReadOnlyList<string> args,
        IGraphToolConsole console)
    {
        var parsed = ParseArguments(args);
        EnsureAllowedOptions(parsed, "input", "json", "help");
        EnsureNoPositionals(parsed, "inspect");

        if (HasFlag(parsed, "help"))
        {
            WriteInspectHelp(console);
            return ExitCodes.Success;
        }

        var inputPath = GetRequiredOption(parsed, "input");
        var asJson = HasFlag(parsed, "json");
        var graph = LoadGraph(inputPath);

        if (asJson)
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

            console.WriteLine(JsonSerializer.Serialize(payload, JsonOptions));
            return ExitCodes.Success;
        }

        console.WriteLine($"isDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
        console.WriteLine($"vertices: {graph.VertexCount}");
        console.WriteLine($"edges: {graph.EdgeCount}");
        console.WriteLine($"dataKeys: {graph.DataKeys.Count}");
        console.WriteLine($"graphData: {graph.GraphData.Count}");

        return ExitCodes.Success;
    }

    private static async Task<int> HandleRenderAsync(
        IReadOnlyList<string> args,
        IGraphToolConsole console,
        IProcessRunner processRunner,
        CancellationToken cancellationToken)
    {
        var parsed = ParseArguments(args);
        EnsureAllowedOptions(
            parsed,
            "input",
            "format",
            "output",
            "graph-name",
            "vertex-label-key",
            "edge-label-key",
            "help");
        EnsureNoPositionals(parsed, "render");

        if (HasFlag(parsed, "help"))
        {
            WriteRenderHelp(console);
            return ExitCodes.Success;
        }

        var inputPath = GetRequiredOption(parsed, "input");
        var format = GetOptionalOption(parsed, "format") ?? "dot";
        var graphName = GetOptionalOption(parsed, "graph-name") ?? "G";
        var vertexLabelKey = GetOptionalOption(parsed, "vertex-label-key");
        var edgeLabelKey = GetOptionalOption(parsed, "edge-label-key");

        if (!IsSupportedRenderFormat(format))
        {
            throw new CliUsageException("Render format must be one of: dot, svg, png.");
        }

        var graph = LoadGraph(inputPath);
        var dot = WriteDot(graph, graphName, vertexLabelKey, edgeLabelKey);
        var outputPath = GetOptionalOption(parsed, "output")
            ?? Path.ChangeExtension(inputPath, format);

        if (format.Equals("dot", StringComparison.OrdinalIgnoreCase))
        {
            WriteTextFile(outputPath, dot);
            console.WriteLine($"Wrote '{Path.GetFullPath(outputPath)}'.");
            return ExitCodes.Success;
        }

        return await RenderWithGraphvizAsync(
                dot,
                outputPath,
                format,
                processRunner,
                console,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static int HandleConvert(
        IReadOnlyList<string> args,
        IGraphToolConsole console)
    {
        var parsed = ParseArguments(args);
        EnsureAllowedOptions(
            parsed,
            "input",
            "to",
            "output",
            "graph-name",
            "vertex-label-key",
            "edge-label-key",
            "help");
        EnsureNoPositionals(parsed, "convert");

        if (HasFlag(parsed, "help"))
        {
            WriteConvertHelp(console);
            return ExitCodes.Success;
        }

        var inputPath = GetRequiredOption(parsed, "input");
        var toFormat = GetOptionalOption(parsed, "to") ?? "dot";
        if (!toFormat.Equals("dot", StringComparison.OrdinalIgnoreCase))
        {
            throw new CliUsageException("Only GraphML to DOT conversion is supported in this version.");
        }

        var graphName = GetOptionalOption(parsed, "graph-name") ?? "G";
        var vertexLabelKey = GetOptionalOption(parsed, "vertex-label-key");
        var edgeLabelKey = GetOptionalOption(parsed, "edge-label-key");
        var outputPath = GetOptionalOption(parsed, "output")
            ?? Path.ChangeExtension(inputPath, "dot");

        var graph = LoadGraph(inputPath);
        var dot = WriteDot(graph, graphName, vertexLabelKey, edgeLabelKey);
        WriteTextFile(outputPath, dot);
        console.WriteLine($"Wrote '{Path.GetFullPath(outputPath)}'.");
        return ExitCodes.Success;
    }

    private static int HandleRun(
        IReadOnlyList<string> args,
        IGraphToolConsole console)
    {
        if (args.Count == 0)
        {
            WriteRunHelp(console);
            return ExitCodes.UsageError;
        }

        if (IsHelpToken(args[0]))
        {
            WriteRunHelp(console);
            return ExitCodes.Success;
        }

        var scenario = args[0];
        var scenarioArgs = args.Skip(1).ToArray();

        if (scenario.Equals("shortest-path", StringComparison.OrdinalIgnoreCase))
        {
            return HandleRunShortestPath(scenarioArgs, console);
        }

        console.WriteErrorLine($"Unknown run scenario '{scenario}'.");
        WriteRunHelp(console);
        return ExitCodes.UsageError;
    }

    private static int HandleRunShortestPath(
        IReadOnlyList<string> args,
        IGraphToolConsole console)
    {
        var parsed = ParseArguments(args);
        EnsureAllowedOptions(
            parsed,
            "input",
            "source",
            "target",
            "algorithm",
            "weight-key",
            "heuristic-key",
            "json",
            "help");
        EnsureNoPositionals(parsed, "run shortest-path");

        if (HasFlag(parsed, "help"))
        {
            WriteRunShortestPathHelp(console);
            return ExitCodes.Success;
        }

        var inputPath = GetRequiredOption(parsed, "input");
        var source = GetRequiredOption(parsed, "source");
        var target = GetRequiredOption(parsed, "target");
        var algorithm = (GetOptionalOption(parsed, "algorithm") ?? "dijkstra")
            .ToLowerInvariant();
        var weightKey = GetOptionalOption(parsed, "weight-key") ?? "weight";
        var heuristicKey = GetOptionalOption(parsed, "heuristic-key");
        var asJson = HasFlag(parsed, "json");

        var graph = LoadGraph(inputPath);
        var directedGraph = AsDirectedGraph(graph);

        if (!directedGraph.ContainsVertex(source))
        {
            console.WriteErrorLine($"Source vertex '{source}' was not found.");
            return ExitCodes.AlgorithmError;
        }

        if (!directedGraph.ContainsVertex(target))
        {
            console.WriteErrorLine($"Target vertex '{target}' was not found.");
            return ExitCodes.AlgorithmError;
        }

        try
        {
            var result = RunShortestPath(
                directedGraph,
                graph.VertexDataById,
                source,
                target,
                algorithm,
                weightKey,
                heuristicKey);

            if (asJson)
            {
                console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
            }
            else
            {
                console.WriteLine($"algorithm: {result.Algorithm}");
                console.WriteLine($"inputDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                console.WriteLine($"source: {result.Source}");
                console.WriteLine($"target: {result.Target}");
                console.WriteLine($"reachable: {result.Reachable.ToString().ToLowerInvariant()}");
                if (result.Reachable)
                {
                    console.WriteLine($"distance: {result.Distance!.Value.ToString("R", CultureInfo.InvariantCulture)}");
                    console.WriteLine($"path: {string.Join(" -> ", result.Path)}");
                }

                if (result.HasNegativeCycle)
                {
                    console.WriteLine("hasNegativeCycle: true");
                    console.WriteLine($"negativeCycleVertices: {string.Join(", ", result.NegativeCycleVertices)}");
                }
            }

            return ExitCodes.Success;
        }
        catch (CliUsageException exception)
        {
            console.WriteErrorLine(exception.Message);
            return ExitCodes.AlgorithmError;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            console.WriteErrorLine(exception.Message);
            return ExitCodes.AlgorithmError;
        }
        catch (ArgumentException exception)
        {
            console.WriteErrorLine(exception.Message);
            return ExitCodes.AlgorithmError;
        }
        catch (InvalidOperationException exception)
        {
            console.WriteErrorLine(exception.Message);
            return ExitCodes.AlgorithmError;
        }
    }

    private static ShortestPathCommandResult RunShortestPath(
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
            throw new CliUsageException($"Vertex '{vertex}' is missing GraphML node data.");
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

        var graphMl = File.ReadAllText(fullPath);
        var edgeDefault = DetectEdgeDefault(graphMl);

        if (edgeDefault.Equals("directed", StringComparison.Ordinal))
        {
            var vertexDataById = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
            var read = GraphMlSerializer.ReadDirectedWithData<string, CliEdge>(
                graphMl,
                (id, data) =>
                {
                    vertexDataById[id] = CopyData(data);
                    return id;
                },
                (source, target, data) => new CliEdge(source, target, CopyData(data)),
                StringComparer.Ordinal);

            return LoadedGraph.ForDirected(
                read.Graph,
                vertexDataById,
                read.DataKeys,
                read.GraphData);
        }

        if (edgeDefault.Equals("undirected", StringComparison.Ordinal))
        {
            var vertexDataById = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
            var read = GraphMlSerializer.ReadUndirectedWithData<string, CliEdge>(
                graphMl,
                (id, data) =>
                {
                    vertexDataById[id] = CopyData(data);
                    return id;
                },
                (source, target, data) => new CliEdge(source, target, CopyData(data)),
                StringComparer.Ordinal);

            return LoadedGraph.ForUndirected(
                read.Graph,
                vertexDataById,
                read.DataKeys,
                read.GraphData);
        }

        throw new NotSupportedException($"Graph edge default '{edgeDefault}' is not supported.");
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

    private static ParsedArguments ParseArguments(IReadOnlyList<string> args)
    {
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var positionals = new List<string>();

        for (var index = 0; index < args.Count; index++)
        {
            var token = args[index];

            if (token.Equals("-h", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("--help", StringComparison.OrdinalIgnoreCase))
            {
                if (!options.TryAdd("help", null))
                {
                    throw new CliUsageException("Option '--help' was provided more than once.");
                }

                continue;
            }

            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                positionals.Add(token);
                continue;
            }

            var optionToken = token[2..];
            if (string.IsNullOrWhiteSpace(optionToken))
            {
                throw new CliUsageException("Invalid option token '--'.");
            }

            string name;
            string? value = null;

            var equalsIndex = optionToken.IndexOf('=', StringComparison.Ordinal);
            if (equalsIndex >= 0)
            {
                name = optionToken[..equalsIndex];
                value = optionToken[(equalsIndex + 1)..];
            }
            else
            {
                name = optionToken;
                if (index + 1 < args.Count && !args[index + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    value = args[index + 1];
                    index++;
                }
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new CliUsageException($"Invalid option '{token}'.");
            }

            if (!options.TryAdd(name, value))
            {
                throw new CliUsageException($"Option '--{name}' was provided more than once.");
            }
        }

        return new ParsedArguments(options, positionals);
    }

    private static void EnsureNoPositionals(ParsedArguments args, string command)
    {
        if (args.Positionals.Count == 0)
        {
            return;
        }

        throw new CliUsageException(
            $"Unexpected positional arguments for '{command}': {string.Join(", ", args.Positionals)}");
    }

    private static void EnsureAllowedOptions(ParsedArguments args, params string[] allowed)
    {
        var allowedSet = new HashSet<string>(allowed, StringComparer.OrdinalIgnoreCase);
        foreach (var option in args.Options.Keys)
        {
            if (!allowedSet.Contains(option))
            {
                throw new CliUsageException($"Unknown option '--{option}'.");
            }
        }
    }

    private static bool HasFlag(ParsedArguments args, string optionName)
    {
        if (!args.Options.TryGetValue(optionName, out var value))
        {
            return false;
        }

        if (value is not null)
        {
            throw new CliUsageException($"Option '--{optionName}' does not take a value.");
        }

        return true;
    }

    private static string GetRequiredOption(ParsedArguments args, string optionName)
    {
        var value = GetOptionalOption(args, optionName);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new CliUsageException($"Option '--{optionName}' is required.");
        }

        return value;
    }

    private static string? GetOptionalOption(ParsedArguments args, string optionName)
    {
        if (!args.Options.TryGetValue(optionName, out var value))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new CliUsageException($"Option '--{optionName}' requires a non-empty value.");
        }

        return value;
    }

    private static bool IsHelpToken(string token) =>
        token.Equals("help", StringComparison.OrdinalIgnoreCase) ||
        token.Equals("-h", StringComparison.OrdinalIgnoreCase) ||
        token.Equals("--help", StringComparison.OrdinalIgnoreCase);

    private static void WriteRootHelp(IGraphToolConsole console)
    {
        console.WriteLine("graph - Net.Code.Graph CLI");
        console.WriteLine(string.Empty);
        console.WriteLine("Usage:");
        console.WriteLine("  graph inspect --input <graph.graphml> [--json]");
        console.WriteLine("  graph render --input <graph.graphml> [--format dot|svg|png] [--output <path>]");
        console.WriteLine("  graph convert --input <graph.graphml> [--to dot] [--output <path>]");
        console.WriteLine("  graph run shortest-path --input <graph.graphml> --source <id> --target <id> [options]");
        console.WriteLine(string.Empty);
        console.WriteLine("Use '--help' on a command for details.");
    }

    private static void WriteInspectHelp(IGraphToolConsole console)
    {
        console.WriteLine("Usage: graph inspect --input <graph.graphml> [--json]");
        console.WriteLine("Summarizes graph structure and GraphML metadata.");
    }

    private static void WriteRenderHelp(IGraphToolConsole console)
    {
        console.WriteLine("Usage: graph render --input <graph.graphml> [--format dot|svg|png] [--output <path>]");
        console.WriteLine("Optional:");
        console.WriteLine("  --graph-name <name>");
        console.WriteLine("  --vertex-label-key <key>");
        console.WriteLine("  --edge-label-key <key>");
    }

    private static void WriteConvertHelp(IGraphToolConsole console)
    {
        console.WriteLine("Usage: graph convert --input <graph.graphml> [--to dot] [--output <path>]");
        console.WriteLine("Converts GraphML input to DOT.");
    }

    private static void WriteRunHelp(IGraphToolConsole console)
    {
        console.WriteLine("Usage: graph run <scenario> [options]");
        console.WriteLine("Scenarios:");
        console.WriteLine("  shortest-path");
    }

    private static void WriteRunShortestPathHelp(IGraphToolConsole console)
    {
        console.WriteLine("Usage:");
        console.WriteLine("  graph run shortest-path --input <graph.graphml> --source <id> --target <id> [options]");
        console.WriteLine("Options:");
        console.WriteLine("  --algorithm dijkstra|bellman-ford|astar (default: dijkstra)");
        console.WriteLine("  --weight-key <key> (default: weight)");
        console.WriteLine("  --heuristic-key <key> (used by astar)");
        console.WriteLine("  --json");
    }

    private sealed class ParsedArguments(
        IReadOnlyDictionary<string, string?> options,
        IReadOnlyList<string> positionals)
    {
        public IReadOnlyDictionary<string, string?> Options { get; } = options;

        public IReadOnlyList<string> Positionals { get; } = positionals;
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
