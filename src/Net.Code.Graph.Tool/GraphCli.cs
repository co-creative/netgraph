using System.Collections.Immutable;
using System.CommandLine;
using System.CommandLine.Help;
using System.CommandLine.Invocation;
using System.CommandLine.Parsing;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Net.Code.Graph.Algorithms.Ranking;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Msagl;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Serialization.Dot;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Tool.Infrastructure;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>
    /// Reads <c>@file</c> as a response file only when the file exists, so that a value such as <c>--graph-name @G</c>
    /// stays a value, as it was in 1.0.0.
    /// </summary>
    private static readonly ParserConfiguration ParserConfiguration = CreateParserConfiguration();

    /// <summary>
    /// Runs the <c>graph</c> command line and returns its exit code. Help, parse errors and command output go to
    /// <paramref name="console"/>; Ctrl+C and <paramref name="cancellationToken"/> both cancel the running command.
    /// </summary>
    public static async Task<int> RunAsync(
        string[] args,
        IGraphToolConsole? console = null,
        IProcessRunner? processRunner = null,
        CancellationToken cancellationToken = default,
        IBrowserLauncher? browser = null)
    {
        ArgumentNullException.ThrowIfNull(args);

        // Options such as --damping 0.85 are written with a dot on every machine. The change stays inside this call.
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        var toolConsole = console ?? SystemGraphToolConsole.Instance;
        var root = GraphCommandLine.Create(
            toolConsole,
            processRunner ?? new SystemProcessRunner(),
            browser ?? SystemBrowserLauncher.Instance);

        using var output = new ConsoleLineWriter(toolConsole.WriteLine);
        using var error = new ConsoleLineWriter(toolConsole.WriteErrorLine);
        var configuration = new InvocationConfiguration { Output = output, Error = error };
        return await InvokeAsync(root.Parse(args, ParserConfiguration), configuration, cancellationToken).ConfigureAwait(false);
    }

    private static ParserConfiguration CreateParserConfiguration()
    {
        var readResponseFile = new ParserConfiguration().ResponseFileTokenReplacer!;
        return new ParserConfiguration
        {
            ResponseFileTokenReplacer = (string token, out IReadOnlyList<string>? replacement, out string? error) =>
            {
                if (File.Exists(token))
                {
                    return readResponseFile(token, out replacement, out error);
                }

                replacement = null;
                error = null;
                return false;
            },
        };
    }

    /// <summary>
    /// Runs the parsed command with the exit codes of 1.0.0: 129 for help and for an unknown option, 1 for any other
    /// command-line error, such as an unknown command or a missing or invalid option value.
    /// </summary>
    private static async Task<int> InvokeAsync(
        ParseResult parseResult,
        InvocationConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var beforeSeparator = parseResult.Tokens
            .TakeWhile(token => token.Type != TokenType.DoubleDash)
            .Select(token => token.Value)
            .ToHashSet(StringComparer.Ordinal);
        var hasUnknownOption = parseResult.UnmatchedTokens.Any(token => token.StartsWith('-') && beforeSeparator.Contains(token));
        var commandLineError = hasUnknownOption ? ExitCodes.HelpOrUnknownOption : (int)CliErrorCode.UsageError;

        switch (parseResult.Action)
        {
            case HelpAction when parseResult.UnmatchedTokens.Count == 0:
                await parseResult.InvokeAsync(configuration, cancellationToken).ConfigureAwait(false);
                return ExitCodes.HelpOrUnknownOption;

            case HelpAction:
                // Help clears the parse errors, but 1.0.0 reported an unknown command instead of showing help.
                foreach (var token in parseResult.UnmatchedTokens)
                {
                    await configuration.Error.WriteLineAsync($"Unrecognized command or argument '{token}'.").ConfigureAwait(false);
                }

                return commandLineError;

            case ParseErrorAction parseError:
                // The error and its suggestions go to standard error, so they never mix with output such as --json.
                parseError.ShowHelp = false;
                await parseResult.InvokeAsync(
                        new InvocationConfiguration { Output = configuration.Error, Error = configuration.Error },
                        cancellationToken)
                    .ConfigureAwait(false);
                if (beforeSeparator.Contains("--json"))
                {
                    var command = CommandPath(parseResult.CommandResult);
                    var message = string.Join(Environment.NewLine, parseResult.Errors.Select(error => error.Message));
                    await configuration.Output.WriteLineAsync(SerializeJson(new ErrorPayload
                    {
                        Command = command,
                        Error = new ErrorDetail(ErrorCodeName(CliErrorCode.UsageError), commandLineError, message, CliHints.CommandHelp(command)),
                    })).ConfigureAwait(false);
                }

                return commandLineError;

            default:
                return await parseResult.InvokeAsync(configuration, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>The words of a command, such as <c>run shortest-path</c>; empty for the tool itself.</summary>
    internal static string CommandPath(CommandResult result)
    {
        var names = new List<string>();
        for (var current = result; current.Command is not RootCommand; current = (CommandResult)current.Parent!)
        {
            names.Add(current.Command.Name);
        }

        names.Reverse();
        return string.Join(' ', names);
    }

    /// <summary>A payload as indented JSON, through the source-generated <see cref="GraphCliJsonContext"/>.</summary>
    private static string SerializeJson<T>(T payload)
        where T : CliPayload =>
        JsonSerializer.Serialize(payload, (JsonTypeInfo<T>)GraphCliJsonContext.Default.GetTypeInfo(typeof(T))!);

    /// <summary>
    /// Runs a shortest-path algorithm. With <paramref name="references"/> (<c>--verify</c>) the payload also gets the
    /// certificate and the verdict of its checker.
    /// </summary>
    private static ShortestPathPayload ComputeShortestPath(
        DirectedAdjacencyGraph<string, AttributedEdge> graph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        string source,
        string target,
        string algorithm,
        string weightKey,
        string? heuristicKey,
        IReadOnlyDictionary<AttributedEdge, EdgeReference>? references)
    {
        static IReadOnlyList<string> CreatePath(IReadOnlyList<string>? path) =>
            path is null ? [] : [.. path];

        Func<AttributedEdge, double> weight = edge => ReadWeight(edge, weightKey);

        if (algorithm.Equals("dijkstra", StringComparison.Ordinal))
        {
            var shortestPaths = graph.Dijkstra(source, weight);
            var reachable = shortestPaths.TryGetPath(target, out var path);
            return new ShortestPathPayload
            {
                Algorithm = "dijkstra",
                Source = source,
                Target = target,
                Reachable = reachable,
                Distance = shortestPaths.DistanceTo(target),
                Path = CreatePath(path),
                Certificate = references is null ? null : SingleSourceCertificate("dijkstra", shortestPaths, references),
                Verification = references is null ? null : VerificationPayload.From(shortestPaths.Verify(graph, weight), references),
            };
        }

        if (algorithm.Equals("bellman-ford", StringComparison.Ordinal))
        {
            var shortestPaths = graph.BellmanFord(source, weight);
            var reachable = shortestPaths.TryGetPath(target, out var path);
            return new ShortestPathPayload
            {
                Algorithm = "bellman-ford",
                Source = source,
                Target = target,
                Reachable = reachable,
                Distance = shortestPaths.DistanceTo(target),
                Path = CreatePath(path),
                HasNegativeCycle = shortestPaths.HasNegativeCycle,
                NegativeCycleVertices = shortestPaths.NegativeCycleVertices
                    .OrderBy(vertex => vertex, StringComparer.Ordinal)
                    .ToArray(),
                Certificate = references is null
                    ? null
                    : shortestPaths.HasNegativeCycle
                        ? new ShortestPathCertificate
                        {
                            Algorithm = "bellman-ford",
                            Source = source,
                            Distances = ImmutableSortedDictionary<string, double>.Empty.WithComparers(StringComparer.Ordinal),
                            ParentEdges = ImmutableSortedDictionary<string, EdgeReference>.Empty.WithComparers(StringComparer.Ordinal),
                            NegativeCycle = [.. shortestPaths.NegativeCycle.Select(edge => references[edge])],
                        }
                        : SingleSourceCertificate("bellman-ford", shortestPaths.Paths, references),
                Verification = references is null ? null : VerificationPayload.From(shortestPaths.Verify(graph, weight), references),
            };
        }

        ShortestPathPayload pathOnly;
        if (algorithm.Equals("astar", StringComparison.Ordinal))
        {
            Func<string, double> heuristicSelector = heuristicKey is null
                ? static _ => 0d
                : vertex => ReadHeuristic(vertex, heuristicKey, vertexDataById);

            var shortestPaths = graph.AStar(source, target, weight, heuristicSelector);
            var reachable = shortestPaths.TryGetPath(target, out var path);
            pathOnly = new ShortestPathPayload
            {
                Algorithm = "astar",
                Source = source,
                Target = target,
                Reachable = reachable,
                Distance = shortestPaths.DistanceTo(target),
                Path = CreatePath(path)
            };
        }
        else if (algorithm.Equals("bidirectional", StringComparison.Ordinal))
        {
            var path = graph.BidirectionalShortestPath(source, target, weight);
            pathOnly = new ShortestPathPayload
            {
                Algorithm = "bidirectional",
                Source = source,
                Target = target,
                Reachable = path is not null,
                Distance = path?.Cost,
                Path = CreatePath(path)
            };
        }
        else
        {
            throw CliException.Usage("Algorithm must be one of: dijkstra, bidirectional, bellman-ford, astar.");
        }

        return references is null ? pathOnly : CertifyPathOnly(pathOnly, graph, weight, references);
    }

    private static double ReadWeight(AttributedEdge edge, string weightKey)
    {
        if (!edge.Attributes.TryGetValue(weightKey, out var rawWeight))
        {
            throw CliException.Algorithm(
                $"Edge '{edge.Source}' -> '{edge.Target}' is missing required weight key '{weightKey}'.");
        }

        if (!double.TryParse(rawWeight, NumberStyles.Float, CultureInfo.InvariantCulture, out var weight))
        {
            throw CliException.Algorithm(
                $"Edge '{edge.Source}' -> '{edge.Target}' has non-numeric weight '{rawWeight}' for key '{weightKey}'.");
        }

        if (double.IsNaN(weight) || double.IsInfinity(weight))
        {
            throw CliException.Algorithm(
                $"Edge '{edge.Source}' -> '{edge.Target}' has non-finite weight '{rawWeight}' for key '{weightKey}'.");
        }

        return weight;
    }

    private static double ReadNonNegativeWeight(AttributedEdge edge, string weightKey)
    {
        var weight = ReadWeight(edge, weightKey);
        if (weight < 0d)
        {
            throw CliException.Algorithm(
                $"Edge '{edge.Source}' -> '{edge.Target}' has negative weight '{weight.ToString(CultureInfo.InvariantCulture)}' for key '{weightKey}'.");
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
            throw CliException.Algorithm($"Vertex '{vertex}' is missing node data.");
        }

        if (!data.TryGetValue(heuristicKey, out var rawHeuristic))
        {
            throw CliException.Algorithm(
                $"Vertex '{vertex}' is missing heuristic key '{heuristicKey}'.");
        }

        if (!double.TryParse(rawHeuristic, NumberStyles.Float, CultureInfo.InvariantCulture, out var heuristic))
        {
            throw CliException.Algorithm(
                $"Vertex '{vertex}' has non-numeric heuristic '{rawHeuristic}' for key '{heuristicKey}'.");
        }

        if (double.IsNaN(heuristic) || double.IsInfinity(heuristic))
        {
            throw CliException.Algorithm(
                $"Vertex '{vertex}' has non-finite heuristic '{rawHeuristic}' for key '{heuristicKey}'.");
        }

        return heuristic;
    }

    /// <summary>
    /// The input path with a new extension; <c>graph.out.dot</c> instead of <c>graph.dot</c> when that would be the input itself.
    /// </summary>
    private static string DefaultOutputPath(string input, string extension)
    {
        var path = Path.ChangeExtension(input, extension);
        return string.Equals(Path.GetFullPath(path), Path.GetFullPath(input), StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(input, "out." + extension)
            : path;
    }

    /// <summary>
    /// The graph as a directed graph; an undirected graph gets an edge in each direction. Each copied edge is added to
    /// <paramref name="references"/>, when given, with the reference of the file edge it copies.
    /// </summary>
    private static DirectedAdjacencyGraph<string, AttributedEdge> AsDirectedGraph(
        GraphDocument graph,
        Dictionary<AttributedEdge, EdgeReference>? references = null)
    {
        if (graph.IsDirected)
        {
            return graph.DirectedGraph!;
        }

        var directed = Graph.CreateDirected<string, AttributedEdge>(StringComparer.Ordinal);
        foreach (var vertex in graph.Vertices)
        {
            directed.AddVertex(vertex);
        }

        foreach (var edge in graph.Edges)
        {
            directed.AddEdge(Copy(edge, edge.Source, edge.Target, references));
            if (!string.Equals(edge.Source, edge.Target, StringComparison.Ordinal))
            {
                directed.AddEdge(Copy(edge, edge.Target, edge.Source, references));
            }
        }

        return directed;
    }

    /// <summary>
    /// The graph as an undirected graph. Each copied edge is added to <paramref name="references"/>, when given, with
    /// the reference of the file edge it copies.
    /// </summary>
    private static UndirectedGraph<string, AttributedEdge> AsUndirectedGraph(
        GraphDocument graph,
        Dictionary<AttributedEdge, EdgeReference>? references = null)
    {
        if (!graph.IsDirected)
        {
            return graph.UndirectedGraph!;
        }

        var undirected = Graph.CreateUndirected<string, AttributedEdge>(StringComparer.Ordinal);
        foreach (var vertex in graph.Vertices)
        {
            undirected.AddVertex(vertex);
        }

        foreach (var edge in graph.Edges)
        {
            undirected.AddEdge(Copy(edge, edge.Source, edge.Target, references));
        }

        return undirected;
    }

    private static AttributedEdge Copy(AttributedEdge edge, string source, string target, Dictionary<AttributedEdge, EdgeReference>? references)
    {
        var copy = new AttributedEdge(source, target, edge.Attributes);
        if (references is not null)
        {
            references.Add(copy, references[edge]);
        }

        return copy;
    }

    private static UndirectedEdge NormalizeUndirectedEdge(string source, string target) =>
        string.CompareOrdinal(source, target) <= 0
            ? new UndirectedEdge(source, target)
            : new UndirectedEdge(target, source);

    private static UndirectedConnectivityAnalysis AnalyzeUndirectedConnectivity(GraphDocument graph)
    {
        var analysis = AsUndirectedGraph(graph).AnalyzeConnectivity();
        return new UndirectedConnectivityAnalysis(
            analysis.ArticulationPoints.Order(StringComparer.Ordinal).ToArray(),
            SortUndirectedEdges(analysis.Bridges));
    }

    private static UndirectedEdge[] SortUndirectedEdges(IEnumerable<AttributedEdge> edges) =>
        edges
            .Select(edge => NormalizeUndirectedEdge(edge.Source, edge.Target))
            .OrderBy(edge => edge.Source, StringComparer.Ordinal)
            .ThenBy(edge => edge.Target, StringComparer.Ordinal)
            .ToArray();

    private static IReadOnlyList<IReadOnlyList<string>> NormalizeComponents(
        IReadOnlyList<IReadOnlyList<string>> components)
    {
        return components
            .Select(component => component.OrderBy(vertex => vertex, StringComparer.Ordinal).ToArray())
            .OrderBy(component => component.Length == 0 ? string.Empty : component[0], StringComparer.Ordinal)
            .ThenBy(component => component.Length)
            .Cast<IReadOnlyList<string>>()
            .ToArray();
    }

    /// <summary>The position in <paramref name="components"/> of the component that holds each vertex.</summary>
    private static ImmutableSortedDictionary<string, int> ComponentOf(IReadOnlyList<IReadOnlyList<string>> components) =>
        components
            .SelectMany((component, index) => component.Select(vertex => KeyValuePair.Create(vertex, index)))
            .ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

    /// <summary>Runs Graphviz <c>dot</c> to lay out and draw <paramref name="dot"/> into <paramref name="outputPath"/>.</summary>
    private static async Task RenderWithGraphvizAsync(
        string dot,
        string outputPath,
        string format,
        IProcessRunner processRunner,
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
                throw new CliException(
                    CliErrorCode.DependencyMissing,
                    "Graphviz 'dot' executable was not found. Install Graphviz and ensure 'dot' is available on PATH.",
                    CliHints.InstallGraphviz);
            }

            if (result.ExitCode != 0)
            {
                var message = $"Graphviz failed with exit code {result.ExitCode}.";
                throw new CliException(
                    CliErrorCode.RuntimeError,
                    string.IsNullOrWhiteSpace(result.StandardError) ? message : message + Environment.NewLine + result.StandardError.Trim());
            }
        }
        finally
        {
            TryDeleteFile(tempDotPath);
        }
    }

    /// <summary>
    /// Writes DOT: for <c>convert</c> with every attribute of the file, for <c>render</c> with labels only, because
    /// Graphviz reads attributes such as <c>weight</c> as layout instructions.
    /// </summary>
    private static string WriteDot(
        GraphDocument graph,
        string graphName,
        string? vertexLabelKey,
        string? edgeLabelKey,
        bool keepAttributes = false)
    {
        var options = new DotWriteOptions<string, AttributedEdge>
        {
            GraphName = graphName,
            VertexAttributesSelector = keepAttributes ? vertex => graph.VertexAttributes[vertex] : null,
            EdgeAttributesSelector = keepAttributes ? edge => edge.Attributes : null,
            VertexLabelSelector = CreateVertexLabelSelector(graph.VertexAttributes, vertexLabelKey),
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

    private static Func<AttributedEdge, string?>? CreateEdgeLabelSelector(string? edgeLabelKey)
    {
        if (edgeLabelKey is null)
        {
            return null;
        }

        return edge => edge.Attributes.TryGetValue(edgeLabelKey, out var value) ? value : null;
    }

    /// <summary>Whether an input path means standard input.</summary>
    private static bool IsStandardInput(string input) => input == "-";

    /// <summary>The format <c>--input-format</c> names, or <see langword="null"/> to detect it.</summary>
    private static GraphFormat? ParseInputFormat(string? inputFormat) => inputFormat?.ToLowerInvariant() switch
    {
        null => null,
        "graphml" => GraphFormat.GraphMl,
        "dot" => GraphFormat.Dot,
        "gml" => GraphFormat.Gml,
        _ => throw CliException.Usage($"Unknown format '{inputFormat}' for '--input-format'. Use graphml, dot or gml."),
    };

    /// <summary>
    /// The output path of a command that writes a file: <c>--output</c>, or the input path with a new extension; reading
    /// standard input, there is no input path, so <c>--output</c> is required.
    /// </summary>
    private static string OutputPathFor(string input, string? output, string extension) =>
        output ?? (IsStandardInput(input)
            ? throw CliException.Usage("Reading the graph from standard input, name the file to write with '--output'.")
            : DefaultOutputPath(input, extension));

    /// <summary>A map written with its keys in ordinal order, so that the JSON output is the same on every run.</summary>
    private static ImmutableSortedDictionary<string, T> Sorted<T>(IEnumerable<KeyValuePair<string, T>> values) =>
        values.ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

    private static void WriteTextFile(string path, string content)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw CliException.Usage("Option '--output' must be a non-empty path.");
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

    /// <summary>The command being run, by its path such as <c>run shortest-path</c>, and whether it writes JSON.</summary>
    /// <param name="Command">The words of the command.</param>
    /// <param name="Json">Whether <c>--json</c> was given.</param>
    /// <param name="InputFormat">The value of <c>--input-format</c>, or <see langword="null"/> to detect the format.</param>
    /// <param name="Verify">Whether <c>--verify</c> was given.</param>
    internal sealed record Invocation(string Command, bool Json, string? InputFormat, bool Verify = false);

    internal sealed partial class CommandRuntime(IGraphToolConsole console, IProcessRunner processRunner, IBrowserLauncher browser)
    {
        private readonly IGraphToolConsole _console = console;
        private readonly IProcessRunner _processRunner = processRunner;
        private readonly IBrowserLauncher _browser = browser;

        public int Inspect(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);

                if (invocation.Json)
                {
                    WriteJson(invocation, new InspectPayload
                    {
                        IsDirected = graph.IsDirected,
                        VertexCount = graph.VertexCount,
                        EdgeCount = graph.EdgeCount,
                        DataKeys =
                        [
                            .. graph.DataKeys
                                .OrderBy(key => key.Id, StringComparer.Ordinal)
                                .Select(key => new DataKeyPayload(
                                    key.Id,
                                    key.Target.ToString().ToLowerInvariant(),
                                    key.AttributeName,
                                    key.AttributeType)),
                        ],
                        GraphData = Sorted(graph.GraphAttributes),
                    });
                    return ExitCodes.Success;
                }

                _console.WriteLine($"isDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"vertices: {graph.VertexCount}");
                _console.WriteLine($"edges: {graph.EdgeCount}");
                _console.WriteLine($"dataKeys: {graph.DataKeys.Count}");
                _console.WriteLine($"graphData: {graph.GraphAttributes.Count}");

                return ExitCodes.Success;
            });

        public Task<int> RenderAsync(
            Invocation invocation,
            string input,
            string format,
            string? output,
            string graphName,
            string? vertexLabelKey,
            string? edgeLabelKey,
            string layout,
            CancellationToken cancellationToken) =>
            ExecuteCommonAsync(invocation, async () =>
            {
                if (!IsSupportedRenderFormat(format))
                {
                    throw CliException.Usage("Render format must be one of: dot, svg, png.");
                }

                if (layout.Equals("msagl", StringComparison.OrdinalIgnoreCase))
                {
                    return RenderWithMsagl(invocation, input, format, output, vertexLabelKey, cancellationToken);
                }

                if (!layout.Equals("graphviz", StringComparison.OrdinalIgnoreCase))
                {
                    throw CliException.Usage($"Unknown layout '{layout}' for '--layout'. Use graphviz or msagl.");
                }

                var graph = LoadGraph(invocation, input);
                var dot = WriteDot(graph, graphName, vertexLabelKey, edgeLabelKey);
                var outputPath = OutputPathFor(input, output, format);

                if (format.Equals("dot", StringComparison.OrdinalIgnoreCase))
                {
                    WriteTextFile(outputPath, dot);
                }
                else
                {
                    await RenderWithGraphvizAsync(dot, outputPath, format, _processRunner, cancellationToken).ConfigureAwait(false);
                }

                return ReportRendered(invocation, format, "graphviz", outputPath);
            });

        private int RenderWithMsagl(Invocation invocation, string input, string format, string? output, string? vertexLabelKey, CancellationToken cancellationToken)
        {
            if (!format.Equals("svg", StringComparison.OrdinalIgnoreCase))
            {
                throw CliException.Usage("The msagl layout writes SVG only; add '--format svg'.");
            }

            var graph = LoadGraph(invocation, input);
            var label = CreateVertexLabelSelector(graph.VertexAttributes, vertexLabelKey);
            var options = new MsaglLayoutOptions<string> { VertexLabel = label is null ? null : vertex => label(vertex) ?? vertex };
            var svg = graph.IsDirected
                ? graph.DirectedGraph!.ComputeLayout(options, cancellationToken).ToSvg()
                : graph.UndirectedGraph!.ComputeLayout(options, cancellationToken).ToSvg();
            var outputPath = OutputPathFor(input, output, format);
            WriteTextFile(outputPath, svg);
            return ReportRendered(invocation, format, "msagl", outputPath);
        }

        /// <summary>Reports the file a render wrote: its path, or with <c>--json</c> a <see cref="RenderPayload"/>.</summary>
        private int ReportRendered(Invocation invocation, string format, string layout, string outputPath)
        {
            var fullPath = Path.GetFullPath(outputPath);
            if (invocation.Json)
            {
                WriteJson(invocation, new RenderPayload { Format = format.ToLowerInvariant(), Layout = layout, OutputPath = fullPath });
            }
            else
            {
                _console.WriteLine($"Wrote '{fullPath}'.");
            }

            return ExitCodes.Success;
        }

        public int Convert(
            Invocation invocation,
            string input,
            string to,
            string? output,
            string graphName,
            string? vertexLabelKey,
            string? edgeLabelKey) =>
            ExecuteCommon(invocation, () =>
            {
                var (format, extension) = to.ToLowerInvariant() switch
                {
                    "dot" or "gv" => (GraphFormat.Dot, "dot"),
                    "graphml" => (GraphFormat.GraphMl, "graphml"),
                    "gml" => (GraphFormat.Gml, "gml"),
                    _ => throw CliException.Usage($"Unknown format '{to}' for '--to'. Use dot, graphml or gml."),
                };

                var graph = LoadGraph(invocation, input);
                var text = format == GraphFormat.Dot
                    ? WriteDot(graph, graphName, vertexLabelKey, edgeLabelKey, keepAttributes: true)
                    : GraphWriter.Write(graph, format);
                // Reading standard input without --output, the text goes to standard output, as generate does.
                string? outputPath = null;
                if (output is not null || !IsStandardInput(input))
                {
                    outputPath = output ?? DefaultOutputPath(input, extension);
                    WriteTextFile(outputPath, text);
                    outputPath = Path.GetFullPath(outputPath);
                }

                if (invocation.Json)
                {
                    WriteJson(invocation, new GraphTextPayload
                    {
                        Format = extension,
                        Text = text,
                        VertexCount = graph.VertexCount,
                        EdgeCount = graph.EdgeCount,
                        OutputPath = outputPath,
                    });
                }
                else
                {
                    _console.WriteLine(outputPath is null ? text.TrimEnd() : $"Wrote '{outputPath}'.");
                }

                return ExitCodes.Success;
            });

        public int RunShortestPath(
            Invocation invocation,
            string input,
            string source,
            string target,
            string algorithm,
            string weightKey,
            string? heuristicKey) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var references = invocation.Verify ? EdgeReferenceMap.For(graph) : null;
                var directedGraph = AsDirectedGraph(graph, references);
                RequireVertex(directedGraph.ContainsVertex(source), "Source", source, input);
                RequireVertex(directedGraph.ContainsVertex(target), "Target", target, input);

                ShortestPathPayload result;
                try
                {
                    result = ComputeShortestPath(
                        directedGraph,
                        graph.VertexAttributes,
                        source,
                        target,
                        algorithm.ToLowerInvariant(),
                        weightKey,
                        heuristicKey,
                        references);
                }
                catch (ArgumentOutOfRangeException exception)
                {
                    // Every algorithm but Bellman-Ford rejects a negative weight; ReadWeight has already rejected the rest.
                    throw CliException.Algorithm(exception.Message, CliHints.NegativeWeight);
                }

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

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

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunKShortestPaths(
            Invocation invocation,
            string input,
            string source,
            string target,
            int k,
            string weightKey,
            CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                if (k <= 0)
                {
                    throw CliException.Usage("--k must be a positive number.");
                }

                var graph = LoadGraph(invocation, input);
                RequireVertex(graph.Vertices.Contains(source, StringComparer.Ordinal), "Source", source, input);
                RequireVertex(graph.Vertices.Contains(target, StringComparer.Ordinal), "Target", target, input);

                var paths = graph.IsDirected
                    ? graph.DirectedGraph!.KShortestPaths(source, target, k, edge => ReadWeight(edge, weightKey), cancellationToken)
                    : graph.UndirectedGraph!.KShortestPaths(source, target, k, edge => ReadWeight(edge, weightKey), cancellationToken);
                var result = new KShortestPathsPayload
                {
                    Source = source,
                    Target = target,
                    K = k,
                    Paths = [.. paths.Select(path => new PathPayload(path.Cost, [.. path.Vertices]))],
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine("algorithm: yen");
                _console.WriteLine($"inputDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"source: {result.Source}");
                _console.WriteLine($"target: {result.Target}");
                _console.WriteLine($"paths: {result.Paths.Count}");
                for (var i = 0; i < result.Paths.Count; i++)
                {
                    var entry = result.Paths[i];
                    _console.WriteLine($"{i + 1}. {entry.Distance.ToString("R", CultureInfo.InvariantCulture)}: {string.Join(" -> ", entry.Path)}");
                }

                return ExitCodes.Success;
            });

        public int RunTraversal(Invocation invocation, string input, string start, string strategy, bool reverse) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var directedGraph = AsDirectedGraph(graph);
                if (reverse)
                {
                    directedGraph = Graph.CreateDirected<string, AttributedEdge>(
                        directedGraph.Edges.Select(edge => new AttributedEdge(edge.Target, edge.Source, edge.Attributes)),
                        StringComparer.Ordinal);
                    foreach (var vertex in graph.Vertices)
                    {
                        directedGraph.AddVertex(vertex);
                    }
                }

                RequireVertex(directedGraph.ContainsVertex(start), "Start", start, input);

                var normalizedStrategy = strategy.ToLowerInvariant();
                IReadOnlyList<string> visitOrder = normalizedStrategy switch
                {
                    "bfs" => directedGraph.Algorithms().Traversal().BreadthFirst(start).VisitOrder,
                    "dfs" => directedGraph.Algorithms().Traversal().DepthFirst(start).VisitOrder,
                    _ => throw CliException.Usage("Traversal strategy must be one of: bfs, dfs.")
                };

                var result = new TraversalPayload
                {
                    Strategy = normalizedStrategy,
                    Start = start,
                    Reverse = reverse,
                    VisitOrder = visitOrder
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"strategy: {result.Strategy}");
                _console.WriteLine($"inputDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"start: {result.Start}");
                _console.WriteLine($"reverse: {result.Reverse.ToString().ToLowerInvariant()}");
                _console.WriteLine($"visited: {result.VisitOrder.Count}");
                _console.WriteLine($"visitOrder: {string.Join(" -> ", result.VisitOrder)}");
                return ExitCodes.Success;
            });

        public int RunTopologicalSort(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                if (!graph.IsDirected)
                {
                    throw CliException.Algorithm("Topological sort requires a directed input graph.");
                }

                var result = graph.DirectedGraph!
                    .Algorithms()
                    .Structure()
                    .TopologicalSort();

                var references = invocation.Verify ? EdgeReferenceMap.For(graph) : null;
                var payload = new TopologicalSortPayload
                {
                    HasCycle = result.HasCycle,
                    Order = [.. result.Order],
                    CycleVertices = [.. result.CycleVertices.Order(StringComparer.Ordinal)],
                    Certificate = references is null ? null : new TopologicalSortCertificate([.. result.Order], [.. result.Cycle]),
                    Verification = references is null ? null : VerificationPayload.From(result.Verify(graph.DirectedGraph!), references),
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, payload);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"hasCycle: {payload.HasCycle.ToString().ToLowerInvariant()}");
                _console.WriteLine($"orderCount: {payload.Order.Count}");
                _console.WriteLine($"order: {string.Join(" -> ", payload.Order)}");
                if (payload.HasCycle)
                {
                    _console.WriteLine($"cycleVertices: {string.Join(", ", payload.CycleVertices)}");
                }

                WriteVerification(payload.Verification);
                return ExitCodes.Success;
            });

        public int RunComponents(Invocation invocation, string input, string kind) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var references = invocation.Verify ? EdgeReferenceMap.For(graph) : null;
                var directedGraph = AsDirectedGraph(graph, references);
                var normalizedKind = kind.ToLowerInvariant();

                var (found, componentKind) = normalizedKind switch
                {
                    "weak" => (directedGraph.Algorithms().Structure().WeaklyConnectedComponents(), ComponentKind.Weak),
                    "strong" => (directedGraph.Algorithms().Structure().StronglyConnectedComponents(), ComponentKind.Strong),
                    _ => throw CliException.Usage("Component kind must be one of: weak, strong.")
                };
                var components = NormalizeComponents(found.Components);

                var result = new ComponentsPayload
                {
                    Kind = normalizedKind,
                    Components = components,
                    Certificate = references is null ? null : new ComponentsCertificate(ComponentOf(components)),
                    Verification = references is null ? null : VerificationPayload.From(found.Verify(directedGraph, componentKind), references),
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"kind: {result.Kind}");
                _console.WriteLine($"inputDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"componentCount: {result.Components.Count}");
                for (var index = 0; index < result.Components.Count; index++)
                {
                    _console.WriteLine($"component[{index}]: {string.Join(", ", result.Components[index])}");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunCutVertices(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var analysis = AnalyzeUndirectedConnectivity(graph);
                var result = new CutVerticesPayload
                {
                    InputDirected = graph.IsDirected,
                    Vertices = analysis.ArticulationPoints
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"cutVertexCount: {result.Vertices.Count}");
                _console.WriteLine($"cutVertices: {string.Join(", ", result.Vertices)}");
                return ExitCodes.Success;
            });

        public int RunBridges(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var analysis = AnalyzeUndirectedConnectivity(graph);
                var result = new BridgesPayload
                {
                    InputDirected = graph.IsDirected,
                    Bridges = [.. analysis.Bridges.Select(edge => new EdgePayload(edge.Source, edge.Target))],
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"bridgeCount: {result.Bridges.Count}");
                foreach (var edge in result.Bridges)
                {
                    _console.WriteLine($"bridge: {edge.Source} -- {edge.Target}");
                }

                return ExitCodes.Success;
            });

        public int RunMaximalMatching(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var references = invocation.Verify ? EdgeReferenceMap.For(graph) : null;
                var undirected = AsUndirectedGraph(graph, references);
                var matching = undirected.GreedyMaximalMatching();
                var result = new MaximalMatchingPayload
                {
                    InputDirected = graph.IsDirected,
                    Algorithm = "greedy",
                    Edges = [.. SortUndirectedEdges(matching.Edges).Select(edge => new EdgePayload(edge.Source, edge.Target))],
                    Certificate = references is null
                        ? null
                        : new MatchingCertificate(ReferencesInFileOrder(matching.Edges, references), matching.VertexCover is null ? null : [.. matching.VertexCover]),
                    Verification = references is null ? null : VerificationPayload.From(matching.Verify(undirected), references),
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"algorithm: {result.Algorithm}");
                _console.WriteLine($"matchingSize: {result.Edges.Count}");
                foreach (var edge in result.Edges)
                {
                    _console.WriteLine($"match: {edge.Source} -- {edge.Target}");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunColoring(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var references = invocation.Verify ? EdgeReferenceMap.For(graph) : null;
                var undirected = AsUndirectedGraph(graph, references);
                var coloring = undirected.Algorithms().Coloring().Greedy();
                var result = new ColoringPayload
                {
                    InputDirected = graph.IsDirected,
                    ColorCount = coloring.ColorCount,
                    Colors = Sorted(coloring.Colors),
                    Certificate = references is null ? null : new ColoringCertificate(Sorted(coloring.Colors)),
                    Verification = references is null ? null : VerificationPayload.From(coloring.Verify(undirected), references),
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"colorCount: {result.ColorCount}");
                foreach (var entry in result.Colors)
                {
                    _console.WriteLine($"color: {entry.Key} -> {entry.Value}");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunBipartite(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var references = invocation.Verify ? EdgeReferenceMap.For(graph) : null;
                var undirected = AsUndirectedGraph(graph, references);
                var bipartition = undirected.Bipartition();
                var result = new BipartitePayload
                {
                    InputDirected = graph.IsDirected,
                    IsBipartite = bipartition.IsBipartite,
                    Left = [.. bipartition.Left],
                    Right = [.. bipartition.Right],
                    OddCycle = [.. bipartition.OddCycle],
                    Certificate = references is null ? null : new BipartiteCertificate([.. bipartition.Left], [.. bipartition.Right], [.. bipartition.OddCycle]),
                    Verification = references is null ? null : VerificationPayload.From(bipartition.Verify(undirected), references),
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"isBipartite: {result.IsBipartite.ToString().ToLowerInvariant()}");
                if (result.IsBipartite)
                {
                    _console.WriteLine($"left: {string.Join(", ", result.Left)}");
                    _console.WriteLine($"right: {string.Join(", ", result.Right)}");
                }
                else
                {
                    _console.WriteLine($"oddCycle: {string.Join(" -> ", result.OddCycle)}");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunResilience(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var undirected = AsUndirectedGraph(graph);
                var resilience = undirected.Algorithms().Resilience().Connectivity();
                var result = new ResiliencePayload
                {
                    InputDirected = graph.IsDirected,
                    IsConnected = resilience.IsConnected,
                    EdgeConnectivity = resilience.EdgeConnectivity,
                    VertexConnectivity = resilience.VertexConnectivity
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"isConnected: {result.IsConnected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"edgeConnectivity: {result.EdgeConnectivity}");
                _console.WriteLine($"vertexConnectivity: {result.VertexConnectivity}");
                return ExitCodes.Success;
            });

        public int RunPageRank(Invocation invocation, string input, int maxIterations, double damping, double tolerance) =>
            ExecuteCommon(invocation, () =>
            {
                if (maxIterations <= 0)
                {
                    throw CliException.Usage("max-iterations must be a positive integer.");
                }

                if (damping < 0d || damping > 1d)
                {
                    throw CliException.Usage("damping must be between 0 and 1.");
                }

                if (tolerance <= 0d || double.IsNaN(tolerance) || double.IsInfinity(tolerance))
                {
                    throw CliException.Usage("tolerance must be a positive finite number.");
                }

                var graph = LoadGraph(invocation, input);
                var options = new PageRankOptions<string>
                {
                    MaxIterations = maxIterations,
                    DampingFactor = damping,
                    Tolerance = tolerance
                };

                var pageRank = graph.IsDirected
                    ? graph.DirectedGraph!.Algorithms().Ranking().PageRank(options)
                    : graph.UndirectedGraph!.Algorithms().Ranking().PageRank(options);
                var result = new PageRankPayload
                {
                    InputDirected = graph.IsDirected,
                    Converged = pageRank.Converged,
                    IterationCount = pageRank.IterationCount,
                    Scores = Sorted(pageRank.Scores),
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"converged: {result.Converged.ToString().ToLowerInvariant()}");
                _console.WriteLine($"iterationCount: {result.IterationCount}");
                foreach (var entry in result.Scores)
                {
                    _console.WriteLine($"rank: {entry.Key} -> {entry.Value.ToString("G17", CultureInfo.InvariantCulture)}");
                }

                return ExitCodes.Success;
            });

        public int RunCentrality(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var centrality = graph.IsDirected
                    ? graph.DirectedGraph!.Algorithms().Ranking().CentralityMetrics()
                    : graph.UndirectedGraph!.Algorithms().Ranking().CentralityMetrics();
                var result = new CentralityPayload
                {
                    InputDirected = graph.IsDirected,
                    Closeness = Sorted(centrality.Closeness),
                    Betweenness = Sorted(centrality.Betweenness),
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                foreach (var (vertex, closeness) in result.Closeness)
                {
                    var betweenness = result.Betweenness.GetValueOrDefault(vertex);
                    _console.WriteLine(
                        $"centrality: {vertex} -> closeness={closeness.ToString("G17", CultureInfo.InvariantCulture)}, betweenness={betweenness.ToString("G17", CultureInfo.InvariantCulture)}");
                }

                return ExitCodes.Success;
            });

        public int RunIsomorphism(Invocation invocation, string first, string second) =>
            ExecuteCommon(invocation, () =>
            {
                var firstGraph = LoadGraph(invocation, first);
                var secondGraph = LoadGraph(invocation, second);
                if (firstGraph.IsDirected != secondGraph.IsDirected)
                {
                    throw CliException.Algorithm("Both graphs must be directed, or both undirected.");
                }

                var isomorphism = firstGraph.IsDirected
                    ? firstGraph.DirectedGraph!.FindIsomorphism(secondGraph.DirectedGraph!)
                    : firstGraph.UndirectedGraph!.FindIsomorphism(secondGraph.UndirectedGraph!);
                var result = new IsomorphismPayload
                {
                    InputDirected = firstGraph.IsDirected,
                    IsIsomorphic = isomorphism.IsIsomorphic,
                    Mapping = Sorted(isomorphism.Mapping),
                };
                if (invocation.Verify)
                {
                    // Violations name edges of the first graph only, so the references are those of the first file.
                    var verification = firstGraph.IsDirected
                        ? isomorphism.Verify(firstGraph.DirectedGraph!, secondGraph.DirectedGraph!)
                        : isomorphism.Verify(firstGraph.UndirectedGraph!, secondGraph.UndirectedGraph!);
                    result = result with
                    {
                        Certificate = new IsomorphismCertificate(result.Mapping),
                        Verification = VerificationPayload.From(verification, EdgeReferenceMap.For(firstGraph)),
                    };
                }

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"isIsomorphic: {result.IsIsomorphic.ToString().ToLowerInvariant()}");
                foreach (var entry in result.Mapping)
                {
                    _console.WriteLine($"map: {entry.Key} -> {entry.Value}");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunCommunities(
            Invocation invocation,
            string input,
            string algorithm,
            double resolution,
            int? seed,
            string? weightKey) =>
            ExecuteCommon(invocation, () =>
            {
                var name = algorithm.ToLowerInvariant();
                if (name is not ("louvain" or "leiden" or "label-propagation"))
                {
                    throw CliException.Usage("Algorithm must be one of: louvain, leiden, label-propagation.");
                }

                if (!double.IsFinite(resolution) || resolution < 0d)
                {
                    throw CliException.Usage("resolution must be a finite, non-negative number.");
                }

                var graph = LoadGraph(invocation, input);
                var undirected = AsUndirectedGraph(graph);
                var communities = undirected.Algorithms().Communities();
                weightKey ??= graph.InferWeightAttribute();
                Func<AttributedEdge, double> weight = weightKey is null
                    ? static _ => 1d
                    : edge => ReadNonNegativeWeight(edge, weightKey);
                var detected = name switch
                {
                    "louvain" => communities.Louvain(weight, resolution, seed),
                    "leiden" => communities.Leiden(weight, resolution, seed: seed),
                    _ => communities.LabelPropagation(weight, seed),
                };
                var result = new CommunitiesPayload
                {
                    Algorithm = name,
                    InputDirected = graph.IsDirected,
                    Modularity = detected.Modularity,
                    Communities = NormalizeComponents(detected.Communities)
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"algorithm: {result.Algorithm}");
                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"communityCount: {result.Communities.Count}");
                _console.WriteLine($"modularity: {result.Modularity.ToString("G17", CultureInfo.InvariantCulture)}");
                for (var i = 0; i < result.Communities.Count; i++)
                {
                    _console.WriteLine($"community: {i} -> {string.Join(", ", result.Communities[i])}");
                }

                return ExitCodes.Success;
            });

        /// <summary>
        /// Reads the graph from a file, or from standard input when the path is <c>-</c>, in the <c>--input-format</c>
        /// format, or else the format the file name or the content shows.
        /// </summary>
        private GraphDocument LoadGraph(Invocation invocation, string inputPath)
        {
            var format = ParseInputFormat(invocation.InputFormat);
            string text;
            string? fileName = null;
            if (IsStandardInput(inputPath))
            {
                text = _console.Input.ReadToEnd();
            }
            else
            {
                if (string.IsNullOrWhiteSpace(inputPath))
                {
                    throw CliException.Usage("Option '--input' must be a non-empty path.");
                }

                fileName = Path.GetFullPath(inputPath);
                if (!File.Exists(fileName))
                {
                    throw CliException.Usage($"Input file was not found: {fileName}");
                }

                text = File.ReadAllText(fileName);
            }

            try
            {
                return GraphReader.Read(text, format ?? DetectFormat(text, fileName));
            }
            catch (FormatException exception)
            {
                throw new CliException(CliErrorCode.GraphParseError, exception.Message) { Location = FindErrorLocation(exception, text) };
            }
        }

        /// <summary>
        /// The format the file name or the content shows. Text from standard input whose format can't be detected is a
        /// usage error, because <c>--input-format</c> fixes it; an unknown file stays a parse error, as in 1.0.0.
        /// </summary>
        private static GraphFormat DetectFormat(string text, string? fileName)
        {
            try
            {
                return GraphReader.DetectFormat(text, fileName);
            }
            catch (NotSupportedException exception) when (fileName is null)
            {
                throw CliException.Usage(exception.Message, CliHints.InputFormat);
            }
        }

        /// <summary>Writes the payload as the one JSON object on standard output, stamped with the command that wrote it.</summary>
        private void WriteJson<T>(Invocation invocation, T payload)
            where T : CliPayload
        {
            _console.WriteLine(SerializeJson((T)payload.ForCommand(invocation.Command)));
        }

        /// <summary>Writes the one verification line of text output, when <c>--verify</c> was given.</summary>
        private void WriteVerification(VerificationPayload? verification)
        {
            if (verification is not null)
            {
                _console.WriteLine(verification.Summary());
            }
        }

        /// <summary>Fails with an algorithm error when a vertex that an option names is not in the graph.</summary>
        private static void RequireVertex(bool found, string role, string vertex, string input)
        {
            if (!found)
            {
                throw CliException.Algorithm($"{role} vertex '{vertex}' was not found.", CliHints.UnknownVertex(input));
            }
        }

        /// <summary>Runs a command, and reports a failure as <see cref="Fail"/> does.</summary>
        private int ExecuteCommon(Invocation invocation, Func<int> execute)
        {
            try
            {
                RequireChecker(invocation);
                return execute();
            }
            catch (Exception exception) when (TryClassify(exception, out var code))
            {
                return Fail(invocation, exception, code);
            }
        }

        /// <summary>Runs an asynchronous command, and reports a failure as <see cref="Fail"/> does.</summary>
        private async Task<int> ExecuteCommonAsync(Invocation invocation, Func<Task<int>> execute)
        {
            try
            {
                RequireChecker(invocation);
                return await execute().ConfigureAwait(false);
            }
            catch (Exception exception) when (TryClassify(exception, out var code))
            {
                return Fail(invocation, exception, code);
            }
        }

        /// <summary>
        /// Writes the message of a failure to standard error and, with <c>--json</c>, an error payload to standard
        /// output; returns the exit code of the failure.
        /// </summary>
        private int Fail(Invocation invocation, Exception exception, CliErrorCode code)
        {
            _console.WriteErrorLine(exception.Message);
            if (invocation.Json)
            {
                var cli = exception as CliException;
                WriteJson(invocation, new ErrorPayload
                {
                    Error = new ErrorDetail(ErrorCodeName(code), (int)code, exception.Message, cli?.Hint) { Location = cli?.Location },
                });
            }

            return (int)code;
        }

        /// <summary>
        /// The error code of the failures a command reports: the tool's own, unreadable or invalid input, and the
        /// library's argument and state errors, which mean the graph does not suit the algorithm.
        /// </summary>
        private static bool TryClassify(Exception exception, out CliErrorCode code)
        {
            code = exception switch
            {
                CliException cli => cli.Code,
                FormatException or NotSupportedException => CliErrorCode.GraphParseError,
                IOException or UnauthorizedAccessException => CliErrorCode.IoError,
                ArgumentException or InvalidOperationException => CliErrorCode.AlgorithmError,
                _ => 0,
            };
            return code != 0;
        }
    }

    private sealed class UndirectedConnectivityAnalysis(
        IReadOnlyList<string> articulationPoints,
        IReadOnlyList<UndirectedEdge> bridges)
    {
        public IReadOnlyList<string> ArticulationPoints { get; } = articulationPoints;

        public IReadOnlyList<UndirectedEdge> Bridges { get; } = bridges;
    }

    private readonly record struct UndirectedEdge(string Source, string Target);

    private static class ExitCodes
    {
        public const int Success = 0;
        public const int HelpOrUnknownOption = 129;
    }
}
