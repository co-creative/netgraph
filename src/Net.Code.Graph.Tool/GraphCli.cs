using System.Globalization;
using System.Text.Json;
using Cocona;
using Cocona.Application;
using Net.Code.Graph.Algorithms.Ranking;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Msagl;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Serialization.Dot;
using Net.Code.Graph.Serialization.GraphMl;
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
        CancellationToken cancellationToken = default,
        IBrowserLauncher? browser = null)
    {
        ArgumentNullException.ThrowIfNull(args);

        // Options such as --damping 0.85 are written with a dot on every machine. The change stays inside this call.
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        var app = CreateApp(
            args,
            console ?? SystemGraphToolConsole.Instance,
            processRunner ?? new SystemProcessRunner(),
            browser ?? SystemBrowserLauncher.Instance,
            cancellationToken);

        Environment.ExitCode = ExitCodes.Success;
        await app.RunAsync(cancellationToken).ConfigureAwait(false);
        return Environment.ExitCode;
    }

    /// <summary>Builds the application with every command, without running it.</summary>
    internal static CoconaApp CreateApp(
        string[] args,
        IGraphToolConsole console,
        IProcessRunner processRunner,
        IBrowserLauncher browser,
        CancellationToken cancellationToken)
    {
        var runtime = new CommandRuntime(console, processRunner, browser);

        var builder = CoconaApp.CreateBuilder(args);
        var app = builder.Build();

        app.AddCommand(
                "inspect",
                (string input, bool json = false) => runtime.Inspect(input, json))
            .WithDescription("Summarize graph structure and metadata.");

        app.AddCommand(
                "render",
                (string input, string format = "dot", string? output = null, string graphName = "G", string? vertexLabelKey = null, string? edgeLabelKey = null, string layout = "graphviz") =>
                    runtime.RenderAsync(input, format, output, graphName, vertexLabelKey, edgeLabelKey, layout, cancellationToken))
            .WithDescription("Render graph input to DOT, SVG, or PNG; with --layout msagl, to SVG without Graphviz.");

        app.AddCommand(
                "view",
                async ([FromService] ICoconaAppContextAccessor context, [Argument("file", Description = "Graph file: GraphML, DOT or GML; or use --input")] string? file = null, [Option(Description = "Graph file, as for the other commands")] string? input = null, string? output = null, bool noOpen = false, string? title = null, string? weightKey = null, string? vertexLabelKey = null, [Option(Description = "Serve the page from this machine and compute routes on demand, at any size, until Ctrl+C")] bool live = false, [Option(Description = "auto, canvas or webgl")] string renderer = "auto") =>
                {
                    // Ctrl+C cancels Cocona's token; tests cancel the token passed to RunAsync.
                    using var stop = CancellationTokenSource.CreateLinkedTokenSource(context.Current?.CancellationToken ?? default, cancellationToken);
                    return await runtime.ViewAsync(new ViewRequest(file, input, output, noOpen, title, weightKey, vertexLabelKey, live, renderer), stop.Token).ConfigureAwait(false);
                })
            .WithDescription("Open an interactive view of the graph in the browser: layout, routes, components, influence and more.");

        app.AddCommand(
                "convert",
                (string input, string to = "dot", string? output = null, string graphName = "G", string? vertexLabelKey = null, string? edgeLabelKey = null) =>
                    runtime.Convert(input, to, output, graphName, vertexLabelKey, edgeLabelKey))
            .WithDescription("Convert a graph between GraphML, DOT and GML, keeping its attributes.");

        app.AddSubCommand("generate", generate => AddGenerateCommands(generate, runtime))
            .WithDescription("Generate a standard or random graph as DOT.");

        app.AddSubCommand(
            "run",
            run =>
            {
                run.AddCommand(
                        "shortest-path",
                        (string input, string source, string target, string algorithm = "dijkstra", string weightKey = "weight", string? heuristicKey = null, bool json = false) =>
                            runtime.RunShortestPath(input, source, target, algorithm, weightKey, heuristicKey, json))
                    .WithDescription("Run shortest-path scenario on graph input.");

                run.AddCommand(
                        "k-shortest-paths",
                        (string input, string source, string target, int k = 3, string weightKey = "weight", bool json = false) =>
                            runtime.RunKShortestPaths(input, source, target, k, weightKey, json, cancellationToken))
                    .WithDescription("List the k cheapest loopless paths between two vertices (Yen).");

                run.AddCommand(
                        "traversal",
                        (string input, string start, string strategy = "bfs", bool reverse = false, bool json = false) =>
                            runtime.RunTraversal(input, start, strategy, reverse, json))
                    .WithDescription("Run BFS or DFS traversal from a start vertex; --reverse follows edges backwards.");

                run.AddCommand(
                        "topological-sort",
                        (string input, bool json = false) => runtime.RunTopologicalSort(input, json))
                    .WithDescription("Run topological sort on a directed graph.");

                run.AddCommand(
                        "components",
                        (string input, string kind = "weak", bool json = false) =>
                            runtime.RunComponents(input, kind, json))
                    .WithDescription("Compute weakly or strongly connected components.");

                run.AddCommand(
                        "cut-vertices",
                        (string input, bool json = false) => runtime.RunCutVertices(input, json))
                    .WithDescription("Detect articulation points on the undirected projection.");

                run.AddCommand(
                        "bridges",
                        (string input, bool json = false) => runtime.RunBridges(input, json))
                    .WithDescription("Detect bridges on the undirected projection.");

                run.AddCommand(
                        "maximal-matching",
                        (string input, bool json = false) => runtime.RunMaximalMatching(input, json))
                    .WithDescription("Compute a greedy maximal matching on the undirected projection.");

                run.AddCommand(
                        "coloring",
                        (string input, bool json = false) => runtime.RunColoring(input, json))
                    .WithDescription("Compute deterministic greedy coloring on the undirected projection.");

                run.AddCommand(
                        "resilience",
                        (string input, bool json = false) => runtime.RunResilience(input, json))
                    .WithDescription("Compute edge/vertex connectivity resilience on the undirected projection.");

                run.AddCommand(
                        "pagerank",
                        (string input, int maxIterations = 1000, double damping = 0.85, double tolerance = 1e-8, bool json = false) =>
                            runtime.RunPageRank(input, maxIterations, damping, tolerance, json))
                    .WithDescription("Compute PageRank scores.");

                run.AddCommand(
                        "communities",
                        (string input, string algorithm = "louvain", double resolution = 1d, int? seed = null, string? weightKey = null, bool json = false) =>
                            runtime.RunCommunities(input, algorithm, resolution, seed, weightKey, json))
                    .WithDescription("Find communities (louvain, leiden or label-propagation) on the undirected projection.");

                run.AddCommand(
                        "centrality",
                        (string input, bool json = false) => runtime.RunCentrality(input, json))
                    .WithDescription("Compute closeness and betweenness centrality.");

                run.AddCommand(
                        "isomorphism",
                        ([Argument("first", Description = "First graph file: GraphML, DOT or GML")] string first, [Argument("second", Description = "Second graph file, of the same kind (directed or undirected)")] string second, bool json = false) =>
                            runtime.RunIsomorphism(first, second, json))
                    .WithDescription("Test whether two graphs are isomorphic and print a vertex mapping.");

                AddReachabilityCommands(run, runtime);
                AddCliqueCommands(run, runtime, cancellationToken);
                AddTreeCommands(run, runtime);
                AddHeuristicCommands(run, runtime, cancellationToken);
            })
            .WithDescription("Run algorithm scenarios.");

        return app;
    }

    private static ShortestPathCommandResult ComputeShortestPath(
        DirectedAdjacencyGraph<string, AttributedEdge> graph,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        string source,
        string target,
        string algorithm,
        string weightKey,
        string? heuristicKey)
    {
        static IReadOnlyList<string> CreatePath(IReadOnlyList<string>? path) =>
            path is null ? Array.Empty<string>() : path.ToArray();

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
                Distance = shortestPaths.DistanceTo(target),
                Path = CreatePath(path)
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
                Distance = shortestPaths.DistanceTo(target),
                Path = CreatePath(path),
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
                Distance = shortestPaths.DistanceTo(target),
                Path = CreatePath(path)
            };
        }

        if (algorithm.Equals("bidirectional", StringComparison.Ordinal))
        {
            var path = graph.BidirectionalShortestPath(source, target, edge => ReadWeight(edge, weightKey));
            return new ShortestPathCommandResult
            {
                Algorithm = "bidirectional",
                Source = source,
                Target = target,
                Reachable = path is not null,
                Distance = path?.Cost,
                Path = CreatePath(path)
            };
        }

        throw new CliUsageException("Algorithm must be one of: dijkstra, bidirectional, bellman-ford, astar.");
    }

    private static double ReadWeight(AttributedEdge edge, string weightKey)
    {
        if (!edge.Attributes.TryGetValue(weightKey, out var rawWeight))
        {
            throw new GraphDataException(
                $"Edge '{edge.Source}' -> '{edge.Target}' is missing required weight key '{weightKey}'.");
        }

        if (!double.TryParse(rawWeight, NumberStyles.Float, CultureInfo.InvariantCulture, out var weight))
        {
            throw new GraphDataException(
                $"Edge '{edge.Source}' -> '{edge.Target}' has non-numeric weight '{rawWeight}' for key '{weightKey}'.");
        }

        if (double.IsNaN(weight) || double.IsInfinity(weight))
        {
            throw new GraphDataException(
                $"Edge '{edge.Source}' -> '{edge.Target}' has non-finite weight '{rawWeight}' for key '{weightKey}'.");
        }

        return weight;
    }

    private static double ReadNonNegativeWeight(AttributedEdge edge, string weightKey)
    {
        var weight = ReadWeight(edge, weightKey);
        if (weight < 0d)
        {
            throw new GraphDataException(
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
            throw new GraphDataException($"Vertex '{vertex}' is missing node data.");
        }

        if (!data.TryGetValue(heuristicKey, out var rawHeuristic))
        {
            throw new GraphDataException(
                $"Vertex '{vertex}' is missing heuristic key '{heuristicKey}'.");
        }

        if (!double.TryParse(rawHeuristic, NumberStyles.Float, CultureInfo.InvariantCulture, out var heuristic))
        {
            throw new GraphDataException(
                $"Vertex '{vertex}' has non-numeric heuristic '{rawHeuristic}' for key '{heuristicKey}'.");
        }

        if (double.IsNaN(heuristic) || double.IsInfinity(heuristic))
        {
            throw new GraphDataException(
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

    private static DirectedAdjacencyGraph<string, AttributedEdge> AsDirectedGraph(GraphDocument graph)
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
            directed.AddEdge(new AttributedEdge(edge.Source, edge.Target, edge.Attributes));
            if (!string.Equals(edge.Source, edge.Target, StringComparison.Ordinal))
            {
                directed.AddEdge(new AttributedEdge(edge.Target, edge.Source, edge.Attributes));
            }
        }

        return directed;
    }

    private static UndirectedGraph<string, AttributedEdge> AsUndirectedGraph(GraphDocument graph)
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
            undirected.AddEdge(new AttributedEdge(edge.Source, edge.Target, edge.Attributes));
        }

        return undirected;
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

    private static IReadOnlyList<UndirectedEdge> ComputeGreedyMaximalMatching(GraphDocument graph) =>
        SortUndirectedEdges(AsUndirectedGraph(graph).GreedyMaximalMatching().Edges);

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

    private static GraphDocument LoadGraph(string inputPath)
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

        return GraphReader.Read(File.ReadAllText(fullPath), fullPath);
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

    private sealed partial class CommandRuntime(IGraphToolConsole console, IProcessRunner processRunner, IBrowserLauncher browser)
    {
        private readonly IGraphToolConsole _console = console;
        private readonly IProcessRunner _processRunner = processRunner;
        private readonly IBrowserLauncher _browser = browser;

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
                        graphData = ToOrderedDictionary(graph.GraphAttributes)
                    };

                    _console.WriteLine(JsonSerializer.Serialize(payload, JsonOptions));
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
            string input,
            string format,
            string? output,
            string graphName,
            string? vertexLabelKey,
            string? edgeLabelKey,
            string layout,
            CancellationToken cancellationToken) =>
            ExecuteCommonAsync(async () =>
            {
                if (!IsSupportedRenderFormat(format))
                {
                    throw new CliUsageException("Render format must be one of: dot, svg, png.");
                }

                if (layout.Equals("msagl", StringComparison.OrdinalIgnoreCase))
                {
                    return RenderWithMsagl(input, format, output, vertexLabelKey, cancellationToken);
                }

                if (!layout.Equals("graphviz", StringComparison.OrdinalIgnoreCase))
                {
                    throw new CliUsageException($"Unknown layout '{layout}' for '--layout'. Use graphviz or msagl.");
                }

                var graph = LoadGraph(input);
                var dot = WriteDot(graph, graphName, vertexLabelKey, edgeLabelKey);
                var outputPath = output ?? DefaultOutputPath(input, format);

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

        private int RenderWithMsagl(string input, string format, string? output, string? vertexLabelKey, CancellationToken cancellationToken)
        {
            if (!format.Equals("svg", StringComparison.OrdinalIgnoreCase))
            {
                throw new CliUsageException("The msagl layout writes SVG only; add '--format svg'.");
            }

            var graph = LoadGraph(input);
            var label = CreateVertexLabelSelector(graph.VertexAttributes, vertexLabelKey);
            var options = new MsaglLayoutOptions<string> { VertexLabel = label is null ? null : vertex => label(vertex) ?? vertex };
            var svg = graph.IsDirected
                ? graph.DirectedGraph!.ComputeLayout(options, cancellationToken).ToSvg()
                : graph.UndirectedGraph!.ComputeLayout(options, cancellationToken).ToSvg();
            var outputPath = output ?? DefaultOutputPath(input, format);
            WriteTextFile(outputPath, svg);
            _console.WriteLine($"Wrote '{Path.GetFullPath(outputPath)}'.");
            return ExitCodes.Success;
        }

        public int Convert(
            string input,
            string to,
            string? output,
            string graphName,
            string? vertexLabelKey,
            string? edgeLabelKey) =>
            ExecuteCommon(() =>
            {
                var (format, extension) = to.ToLowerInvariant() switch
                {
                    "dot" or "gv" => (GraphFormat.Dot, "dot"),
                    "graphml" => (GraphFormat.GraphMl, "graphml"),
                    "gml" => (GraphFormat.Gml, "gml"),
                    _ => throw new CliUsageException($"Unknown format '{to}' for '--to'. Use dot, graphml or gml."),
                };

                var graph = LoadGraph(input);
                var text = format == GraphFormat.Dot
                    ? WriteDot(graph, graphName, vertexLabelKey, edgeLabelKey, keepAttributes: true)
                    : GraphWriter.Write(graph, format);
                var outputPath = output ?? DefaultOutputPath(input, extension);

                WriteTextFile(outputPath, text);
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
                        graph.VertexAttributes,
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
                catch (GraphDataException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.AlgorithmError;
                }
                catch (CliUsageException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.UsageError;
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

        public int RunKShortestPaths(
            string input,
            string source,
            string target,
            int k,
            string weightKey,
            bool json,
            CancellationToken cancellationToken)
        {
            try
            {
                if (k <= 0)
                {
                    throw new CliUsageException("--k must be a positive number.");
                }

                var graph = LoadGraph(input);
                if (!graph.Vertices.Contains(source, StringComparer.Ordinal))
                {
                    _console.WriteErrorLine($"Source vertex '{source}' was not found.");
                    return ExitCodes.AlgorithmError;
                }

                if (!graph.Vertices.Contains(target, StringComparer.Ordinal))
                {
                    _console.WriteErrorLine($"Target vertex '{target}' was not found.");
                    return ExitCodes.AlgorithmError;
                }

                try
                {
                    var paths = graph.IsDirected
                        ? graph.DirectedGraph!.KShortestPaths(source, target, k, edge => ReadWeight(edge, weightKey), cancellationToken)
                        : graph.UndirectedGraph!.KShortestPaths(source, target, k, edge => ReadWeight(edge, weightKey), cancellationToken);
                    var result = new KShortestPathsCommandResult
                    {
                        Source = source,
                        Target = target,
                        K = k,
                        Paths = paths
                            .Select(path => new KShortestPathsCommandResult.Entry { Distance = path.Cost, Path = path.Vertices.ToArray() })
                            .ToArray()
                    };

                    if (json)
                    {
                        _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    }
                    else
                    {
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
                    }

                    return ExitCodes.Success;
                }
                catch (GraphDataException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.AlgorithmError;
                }
                catch (ArgumentException exception)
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

        public int RunTraversal(
            string input,
            string start,
            string strategy,
            bool reverse,
            bool json)
        {
            try
            {
                var graph = LoadGraph(input);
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

                if (!directedGraph.ContainsVertex(start))
                {
                    _console.WriteErrorLine($"Start vertex '{start}' was not found.");
                    return ExitCodes.AlgorithmError;
                }

                try
                {
                    var normalizedStrategy = strategy.ToLowerInvariant();
                    IReadOnlyList<string> visitOrder = normalizedStrategy switch
                    {
                        "bfs" => directedGraph.Algorithms().Traversal().BreadthFirst(start).VisitOrder,
                        "dfs" => directedGraph.Algorithms().Traversal().DepthFirst(start).VisitOrder,
                        _ => throw new CliUsageException("Traversal strategy must be one of: bfs, dfs.")
                    };

                    var result = new TraversalCommandResult
                    {
                        Strategy = normalizedStrategy,
                        Start = start,
                        Reverse = reverse,
                        VisitOrder = visitOrder
                    };

                    if (json)
                    {
                        _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    }
                    else
                    {
                        _console.WriteLine($"strategy: {result.Strategy}");
                        _console.WriteLine($"inputDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                        _console.WriteLine($"start: {result.Start}");
                        _console.WriteLine($"reverse: {result.Reverse.ToString().ToLowerInvariant()}");
                        _console.WriteLine($"visited: {result.VisitOrder.Count}");
                        _console.WriteLine($"visitOrder: {string.Join(" -> ", result.VisitOrder)}");
                    }

                    return ExitCodes.Success;
                }
                catch (GraphDataException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.AlgorithmError;
                }
                catch (CliUsageException exception)
                {
                    _console.WriteErrorLine(exception.Message);
                    return ExitCodes.UsageError;
                }
                catch (ArgumentException exception)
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

        public int RunTopologicalSort(string input, bool json)
        {
            try
            {
                var graph = LoadGraph(input);
                if (!graph.IsDirected)
                {
                    _console.WriteErrorLine("Topological sort requires a directed input graph.");
                    return ExitCodes.AlgorithmError;
                }

                var result = graph.DirectedGraph!
                    .Algorithms()
                    .Structure()
                    .TopologicalSort();

                var payload = new TopologicalSortCommandResult
                {
                    HasCycle = result.HasCycle,
                    Order = result.Order.ToArray(),
                    CycleVertices = result.CycleVertices
                        .OrderBy(vertex => vertex, StringComparer.Ordinal)
                        .ToArray()
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(payload, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"hasCycle: {payload.HasCycle.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"orderCount: {payload.Order.Count}");
                    _console.WriteLine($"order: {string.Join(" -> ", payload.Order)}");
                    if (payload.HasCycle)
                    {
                        _console.WriteLine($"cycleVertices: {string.Join(", ", payload.CycleVertices)}");
                    }
                }

                return ExitCodes.Success;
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

        public int RunComponents(string input, string kind, bool json)
        {
            try
            {
                var graph = LoadGraph(input);
                var directedGraph = AsDirectedGraph(graph);
                var normalizedKind = kind.ToLowerInvariant();

                IReadOnlyList<IReadOnlyList<string>> components = normalizedKind switch
                {
                    "weak" => NormalizeComponents(
                        directedGraph
                            .Algorithms()
                            .Structure()
                            .WeaklyConnectedComponents()
                            .Components),
                    "strong" => NormalizeComponents(
                        directedGraph
                            .Algorithms()
                            .Structure()
                            .StronglyConnectedComponents()
                            .Components),
                    _ => throw new CliUsageException("Component kind must be one of: weak, strong.")
                };

                var result = new ComponentsCommandResult
                {
                    Kind = normalizedKind,
                    Components = components
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"kind: {result.Kind}");
                    _console.WriteLine($"inputDirected: {graph.IsDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"componentCount: {result.Components.Count}");
                    for (var index = 0; index < result.Components.Count; index++)
                    {
                        _console.WriteLine($"component[{index}]: {string.Join(", ", result.Components[index])}");
                    }
                }

                return ExitCodes.Success;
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

        public int RunCutVertices(string input, bool json)
        {
            try
            {
                var graph = LoadGraph(input);
                var analysis = AnalyzeUndirectedConnectivity(graph);
                var result = new CutVerticesCommandResult
                {
                    InputDirected = graph.IsDirected,
                    Vertices = analysis.ArticulationPoints
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"cutVertexCount: {result.Vertices.Count}");
                    _console.WriteLine($"cutVertices: {string.Join(", ", result.Vertices)}");
                }

                return ExitCodes.Success;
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

        public int RunBridges(string input, bool json)
        {
            try
            {
                var graph = LoadGraph(input);
                var analysis = AnalyzeUndirectedConnectivity(graph);
                var result = new BridgesCommandResult
                {
                    InputDirected = graph.IsDirected,
                    Bridges = analysis.Bridges
                        .Select(edge => new UndirectedEdgeCommandResult { Source = edge.Source, Target = edge.Target })
                        .ToArray()
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"bridgeCount: {result.Bridges.Count}");
                    foreach (var edge in result.Bridges)
                    {
                        _console.WriteLine($"bridge: {edge.Source} -- {edge.Target}");
                    }
                }

                return ExitCodes.Success;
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

        public int RunMaximalMatching(string input, bool json)
        {
            try
            {
                var graph = LoadGraph(input);
                var matching = ComputeGreedyMaximalMatching(graph);
                var result = new MaximalMatchingCommandResult
                {
                    InputDirected = graph.IsDirected,
                    Algorithm = "greedy",
                    Edges = matching
                        .Select(edge => new UndirectedEdgeCommandResult { Source = edge.Source, Target = edge.Target })
                        .ToArray()
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"algorithm: {result.Algorithm}");
                    _console.WriteLine($"matchingSize: {result.Edges.Count}");
                    foreach (var edge in result.Edges)
                    {
                        _console.WriteLine($"match: {edge.Source} -- {edge.Target}");
                    }
                }

                return ExitCodes.Success;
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

        public int RunColoring(string input, bool json)
        {
            return ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var undirected = AsUndirectedGraph(graph);
                var coloring = undirected.Algorithms().Coloring().Greedy();
                var result = new ColoringCommandResult
                {
                    InputDirected = graph.IsDirected,
                    ColorCount = coloring.ColorCount,
                    Colors = coloring.Colors
                        .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                        .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal)
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"colorCount: {result.ColorCount}");
                    foreach (var entry in result.Colors)
                    {
                        _console.WriteLine($"color: {entry.Key} -> {entry.Value}");
                    }
                }

                return ExitCodes.Success;
            });
        }

        public int RunResilience(string input, bool json)
        {
            return ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var undirected = AsUndirectedGraph(graph);
                var resilience = undirected.Algorithms().Resilience().Connectivity();
                var result = new ResilienceCommandResult
                {
                    InputDirected = graph.IsDirected,
                    IsConnected = resilience.IsConnected,
                    EdgeConnectivity = resilience.EdgeConnectivity,
                    VertexConnectivity = resilience.VertexConnectivity
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"isConnected: {result.IsConnected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"edgeConnectivity: {result.EdgeConnectivity}");
                    _console.WriteLine($"vertexConnectivity: {result.VertexConnectivity}");
                }

                return ExitCodes.Success;
            });
        }

        public int RunPageRank(
            string input,
            int maxIterations,
            double damping,
            double tolerance,
            bool json)
        {
            return ExecuteCommon(() =>
            {
                if (maxIterations <= 0)
                {
                    throw new CliUsageException("max-iterations must be a positive integer.");
                }

                if (damping < 0d || damping > 1d)
                {
                    throw new CliUsageException("damping must be between 0 and 1.");
                }

                if (tolerance <= 0d || double.IsNaN(tolerance) || double.IsInfinity(tolerance))
                {
                    throw new CliUsageException("tolerance must be a positive finite number.");
                }

                var graph = LoadGraph(input);
                var options = new PageRankOptions<string>
                {
                    MaxIterations = maxIterations,
                    DampingFactor = damping,
                    Tolerance = tolerance
                };

                var pageRank = graph.IsDirected
                    ? graph.DirectedGraph!.Algorithms().Ranking().PageRank(options)
                    : graph.UndirectedGraph!.Algorithms().Ranking().PageRank(options);
                var result = new PageRankCommandResult
                {
                    InputDirected = graph.IsDirected,
                    Converged = pageRank.Converged,
                    IterationCount = pageRank.IterationCount,
                    Scores = pageRank.Scores
                        .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                        .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal)
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"converged: {result.Converged.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"iterationCount: {result.IterationCount}");
                    foreach (var entry in result.Scores)
                    {
                        _console.WriteLine($"rank: {entry.Key} -> {entry.Value.ToString("G17", CultureInfo.InvariantCulture)}");
                    }
                }

                return ExitCodes.Success;
            });
        }

        public int RunCentrality(string input, bool json)
        {
            return ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var centrality = graph.IsDirected
                    ? graph.DirectedGraph!.Algorithms().Ranking().CentralityMetrics()
                    : graph.UndirectedGraph!.Algorithms().Ranking().CentralityMetrics();
                var result = new CentralityCommandResult
                {
                    InputDirected = graph.IsDirected,
                    Closeness = centrality.Closeness
                        .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                        .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal),
                    Betweenness = centrality.Betweenness
                        .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                        .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal)
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    foreach (var vertex in result.Closeness.Keys)
                    {
                        var closeness = result.Closeness[vertex];
                        var betweenness = result.Betweenness.TryGetValue(vertex, out var score) ? score : 0d;
                        _console.WriteLine(
                            $"centrality: {vertex} -> closeness={closeness.ToString("G17", CultureInfo.InvariantCulture)}, betweenness={betweenness.ToString("G17", CultureInfo.InvariantCulture)}");
                    }
                }

                return ExitCodes.Success;
            });
        }

        public int RunIsomorphism(string first, string second, bool json)
        {
            return ExecuteCommon(() =>
            {
                var firstGraph = LoadGraph(first);
                var secondGraph = LoadGraph(second);
                if (firstGraph.IsDirected != secondGraph.IsDirected)
                {
                    _console.WriteErrorLine("Both graphs must be directed, or both undirected.");
                    return ExitCodes.AlgorithmError;
                }

                var isomorphism = firstGraph.IsDirected
                    ? firstGraph.DirectedGraph!.FindIsomorphism(secondGraph.DirectedGraph!)
                    : firstGraph.UndirectedGraph!.FindIsomorphism(secondGraph.UndirectedGraph!);
                var result = new IsomorphismCommandResult
                {
                    InputDirected = firstGraph.IsDirected,
                    IsIsomorphic = isomorphism.IsIsomorphic,
                    Mapping = isomorphism.Mapping
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"isIsomorphic: {result.IsIsomorphic.ToString().ToLowerInvariant()}");
                    foreach (var entry in result.Mapping)
                    {
                        _console.WriteLine($"map: {entry.Key} -> {entry.Value}");
                    }
                }

                return ExitCodes.Success;
            });
        }

        public int RunCommunities(
            string input,
            string algorithm,
            double resolution,
            int? seed,
            string? weightKey,
            bool json)
        {
            return ExecuteCommon(() =>
            {
                var name = algorithm.ToLowerInvariant();
                if (name is not ("louvain" or "leiden" or "label-propagation"))
                {
                    throw new CliUsageException("Algorithm must be one of: louvain, leiden, label-propagation.");
                }

                if (!double.IsFinite(resolution) || resolution < 0d)
                {
                    throw new CliUsageException("resolution must be a finite, non-negative number.");
                }

                var graph = LoadGraph(input);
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
                var result = new CommunitiesCommandResult
                {
                    Algorithm = name,
                    InputDirected = graph.IsDirected,
                    Modularity = detected.Modularity,
                    Communities = NormalizeComponents(detected.Communities)
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                }
                else
                {
                    _console.WriteLine($"algorithm: {result.Algorithm}");
                    _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                    _console.WriteLine($"communityCount: {result.Communities.Count}");
                    _console.WriteLine($"modularity: {result.Modularity.ToString("G17", CultureInfo.InvariantCulture)}");
                    for (var i = 0; i < result.Communities.Count; i++)
                    {
                        _console.WriteLine($"community: {i} -> {string.Join(", ", result.Communities[i])}");
                    }
                }

                return ExitCodes.Success;
            });
        }

        private int ExecuteCommon(Func<int> execute)
        {
            try
            {
                return execute();
            }
            catch (GraphDataException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.AlgorithmError;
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
            catch (GraphDataException exception)
            {
                _console.WriteErrorLine(exception.Message);
                return ExitCodes.AlgorithmError;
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

    /// <summary>The input file lacks data that the command needs, such as a weight on an edge.</summary>
    private sealed class GraphDataException(string message) : Exception(message);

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

    private sealed class KShortestPathsCommandResult
    {
        public required string Source { get; init; }

        public required string Target { get; init; }

        public required int K { get; init; }

        public required IReadOnlyList<Entry> Paths { get; init; }

        public sealed class Entry
        {
            public required double Distance { get; init; }

            public required IReadOnlyList<string> Path { get; init; }
        }
    }

    private sealed class TraversalCommandResult
    {
        public required string Strategy { get; init; }

        public required string Start { get; init; }

        public required bool Reverse { get; init; }

        public required IReadOnlyList<string> VisitOrder { get; init; }
    }

    private sealed class TopologicalSortCommandResult
    {
        public required bool HasCycle { get; init; }

        public required IReadOnlyList<string> Order { get; init; }

        public required IReadOnlyList<string> CycleVertices { get; init; }
    }

    private sealed class ComponentsCommandResult
    {
        public required string Kind { get; init; }

        public required IReadOnlyList<IReadOnlyList<string>> Components { get; init; }
    }

    private sealed class CutVerticesCommandResult
    {
        public required bool InputDirected { get; init; }

        public required IReadOnlyList<string> Vertices { get; init; }
    }

    private sealed class BridgesCommandResult
    {
        public required bool InputDirected { get; init; }

        public required IReadOnlyList<UndirectedEdgeCommandResult> Bridges { get; init; }
    }

    private sealed class MaximalMatchingCommandResult
    {
        public required bool InputDirected { get; init; }

        public required string Algorithm { get; init; }

        public required IReadOnlyList<UndirectedEdgeCommandResult> Edges { get; init; }
    }

    private sealed class ColoringCommandResult
    {
        public required bool InputDirected { get; init; }

        public required int ColorCount { get; init; }

        public required IReadOnlyDictionary<string, int> Colors { get; init; }
    }

    private sealed class ResilienceCommandResult
    {
        public required bool InputDirected { get; init; }

        public required bool IsConnected { get; init; }

        public required int EdgeConnectivity { get; init; }

        public required int VertexConnectivity { get; init; }
    }

    private sealed class PageRankCommandResult
    {
        public required bool InputDirected { get; init; }

        public required bool Converged { get; init; }

        public required int IterationCount { get; init; }

        public required IReadOnlyDictionary<string, double> Scores { get; init; }
    }

    private sealed class CommunitiesCommandResult
    {
        public required string Algorithm { get; init; }

        public required bool InputDirected { get; init; }

        public required double Modularity { get; init; }

        public required IReadOnlyList<IReadOnlyList<string>> Communities { get; init; }
    }

    private sealed class CentralityCommandResult
    {
        public required bool InputDirected { get; init; }

        public required IReadOnlyDictionary<string, double> Closeness { get; init; }

        public required IReadOnlyDictionary<string, double> Betweenness { get; init; }
    }

    private sealed class IsomorphismCommandResult
    {
        public required bool InputDirected { get; init; }

        public required bool IsIsomorphic { get; init; }

        public required IReadOnlyDictionary<string, string> Mapping { get; init; }
    }

    private sealed class UndirectedEdgeCommandResult
    {
        public required string Source { get; init; }

        public required string Target { get; init; }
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
        public const int UsageError = 1;
        public const int IoError = 2;
        public const int GraphParseError = 3;
        public const int AlgorithmError = 4;
        public const int DependencyMissing = 5;
        public const int RuntimeError = 6;
    }
}
