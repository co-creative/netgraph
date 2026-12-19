using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Json;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>The options of <c>graph view</c>.</summary>
    internal sealed record ViewRequest(
        string? File,
        string? Input,
        string? Output,
        bool NoOpen,
        string? Title,
        string? WeightKey,
        string? VertexLabelKey,
        bool Live,
        string Renderer,
        IReadOnlyList<string> Overlays,
        IReadOnlyList<string> Highlights);

    /// <summary>The options of <c>--view</c> on <c>graph run</c> and <c>graph solve</c>.</summary>
    /// <param name="View">Whether <c>--view</c> was given.</param>
    /// <param name="Output">The page to write, or <see langword="null"/> for the default.</param>
    /// <param name="NoOpen">Whether to write the page without opening it.</param>
    /// <param name="Live">Whether to serve the page instead of writing it.</param>
    /// <param name="Input">The command's <c>--input</c>.</param>
    /// <param name="WeightKey">The edge attribute the command read weights or capacities from, or <see langword="null"/>.</param>
    internal sealed record ResultViewRequest(bool View, string? Output, bool NoOpen, bool Live, string? Input, string? WeightKey);

    internal sealed partial class CommandRuntime
    {
        public Task<int> ViewAsync(Invocation invocation, ViewRequest request, CancellationToken cancellationToken) =>
            ExecuteCommonAsync(invocation, async () =>
            {
                var input = ResolveViewInput(request.File, request.Input);
                var renderer = ParseRenderer(request.Renderer);
                if (request.Live && request.Output is not null)
                {
                    throw CliException.Usage("--output does not apply with --live: the page is served, not written to a file.");
                }

                if (request.Overlays.Count(IsStandardInput) + (IsStandardInput(input) ? 1 : 0) > 1)
                {
                    throw CliException.Usage("Standard input can be read once: give '-' to one of --input and --overlay only.");
                }

                var results = request.Overlays
                    .Select(path => ResultOverlays.Parse(IsStandardInput(path) ? _console.Input.ReadToEnd() : ReadInputFile(path, "--overlay").Text, path))
                    .ToArray();
                var graph = LoadGraph(invocation, input);
                var weight = ResolveViewWeight(graph, request.WeightKey);
                var label = CreateVertexLabelSelector(graph.VertexAttributes, request.VertexLabelKey);
                var names = new OverlayNames();
                var options = new GraphViewOptions<string, AttributedEdge>
                {
                    Title = request.Title ?? (IsStandardInput(input) ? "graph" : Path.GetFileNameWithoutExtension(input)),
                    VertexLabel = label is null ? null : vertex => label(vertex) ?? vertex,
                    EdgeWeight = weight,
                    Renderer = renderer,
                    Overlays =
                    [
                        .. results.Select(result => ResultOverlays.ToOverlay(result, names.Next(OverlayName(result.Command)), graph)),
                        .. request.Highlights.Select(items => ResultOverlays.Highlight(items, names.Next("highlight"), graph)),
                    ],
                };

                return request.Live
                    ? await ServeAsync(invocation, graph, options, request.NoOpen, payload: true, cancellationToken).ConfigureAwait(false)
                    : WritePage(invocation, graph, options, Path.GetFullPath(OutputPathFor(input, request.Output, "html")), request.NoOpen, payload: true);
            });

        /// <summary>
        /// Checks the <c>--view</c> options of a <c>run</c> or <c>solve</c> command before it runs: the command must have an
        /// overlay, and <c>--output</c>, <c>--no-open</c> and <c>--live</c> need <c>--view</c>.
        /// </summary>
        public static void CheckResultView(string command, ResultViewRequest request)
        {
            if (!request.View)
            {
                if (request.Output is not null || request.NoOpen || request.Live)
                {
                    throw CliException.Usage("--output, --no-open and --live apply with --view only.");
                }

                return;
            }

            if (command != "solve" && !ResultOverlays.Commands.Contains(command))
            {
                throw ResultOverlays.Unsupported(command);
            }

            if (request.Live && request.Output is not null)
            {
                throw CliException.Usage("--output does not apply with --live: the page is served, not written to a file.");
            }

            if (request.Input is { } input && IsStandardInput(input) && request.Output is null && !request.Live)
            {
                throw CliException.Usage("Reading the graph from standard input, name the page to write with '--output', or use '--live'.");
            }
        }

        /// <summary>
        /// Runs a <c>run</c> command and, with <c>--view</c>, opens the viewer on the graph it read with its result as an
        /// overlay. With <c>--json</c>, standard output keeps only the command's payload and the view's lines go to
        /// standard error; a failure of the view itself is reported on standard error only, after the payload.
        /// </summary>
        public Task<int> RunWithViewAsync(Invocation invocation, ResultViewRequest request, Func<Task<int>> run, CancellationToken cancellationToken) =>
            ExecuteCommonAsync(invocation, async () =>
            {
                CheckResultView(invocation.Command, request);
                var exitCode = await run().ConfigureAwait(false);
                if (!request.View || exitCode != ExitCodes.Success)
                {
                    return exitCode;
                }

                try
                {
                    return await ViewResultAsync(invocation, request, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception exception) when (TryClassify(exception, out var code))
                {
                    _console.WriteErrorLine(exception.Message);
                    return (int)code;
                }
            });

        private async Task<int> ViewResultAsync(Invocation invocation, ResultViewRequest request, CancellationToken cancellationToken)
        {
            var (graph, input) = _lastGraph ?? throw new InvalidOperationException("The command read no graph.");
            var result = ResultOverlays.From(_published ?? throw new InvalidOperationException("The command wrote no result."));
            var options = new GraphViewOptions<string, AttributedEdge>
            {
                Title = IsStandardInput(input) ? "graph" : Path.GetFileNameWithoutExtension(input),
                EdgeWeight = ResultWeight(graph, request.WeightKey),
                Overlays = [ResultOverlays.ToOverlay(result, OverlayName(result.Command), graph)],
            };

            return request.Live
                ? await ServeAsync(invocation, graph, options, request.NoOpen, payload: false, cancellationToken).ConfigureAwait(false)
                : WritePage(invocation, graph, options, Path.GetFullPath(OutputPathFor(input, request.Output, "html")), request.NoOpen, payload: false);
        }

        /// <summary>
        /// The weights the command used, so that the page's routes and edge labels agree with the result: the command's
        /// key when every edge has a number for it, and otherwise what <c>graph view</c> would choose.
        /// </summary>
        private static Func<AttributedEdge, double>? ResultWeight(GraphDocument graph, string? key) =>
            key is not null && graph.Edges.All(edge => edge.Attributes.TryGetValue(key, out var value) && double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number) && double.IsFinite(number))
                ? edge => ReadWeight(edge, key)
                : ResolveViewWeight(graph, weightKey: null);

        /// <summary>
        /// Writes the page. With <paramref name="payload"/>, <c>--json</c> writes the <see cref="ViewPayload"/>; without,
        /// the page follows another command's output, so with <c>--json</c> its line goes to standard error.
        /// </summary>
        private int WritePage(Invocation invocation, GraphDocument graph, GraphViewOptions<string, AttributedEdge> options, string outputPath, bool noOpen, bool payload)
        {
            var html = graph.IsDirected
                ? GraphView.ToHtml(graph.DirectedGraph!, options)
                : GraphView.ToHtml(graph.UndirectedGraph!, options);
            WriteTextFile(outputPath, html);
            if (invocation.Json && payload)
            {
                WriteJson(invocation, new ViewPayload { OutputPath = outputPath, Url = null });
            }
            else
            {
                (invocation.Json ? (Action<string>)_console.WriteErrorLine : _console.WriteLine)($"Wrote '{outputPath}'.");
            }

            if (!noOpen && !_browser.TryOpen(outputPath))
            {
                _console.WriteErrorLine("Could not start a browser; open the file above manually.");
            }

            return ExitCodes.Success;
        }

        /// <summary>
        /// Serves the page with routes on demand until the command is cancelled (Ctrl+C). With <c>--json</c>, standard
        /// output gets only the <see cref="ViewPayload"/> with the address (when <paramref name="payload"/> is set), and
        /// the progress lines go to standard error.
        /// </summary>
        private async Task<int> ServeAsync(Invocation invocation, GraphDocument graph, GraphViewOptions<string, AttributedEdge> options, bool noOpen, bool payload, CancellationToken cancellationToken)
        {
            Action<string> progress = invocation.Json ? _console.WriteErrorLine : _console.WriteLine;
            var server = graph.IsDirected
                ? GraphViewServer.Start(graph.DirectedGraph!, options)
                : GraphViewServer.Start(graph.UndirectedGraph!, options);
            await using (server.ConfigureAwait(false))
            {
                if (invocation.Json && payload)
                {
                    WriteJson(invocation, new ViewPayload { OutputPath = null, Url = server.Url.AbsoluteUri });
                }

                progress($"Serving the graph view at {server.Url.AbsoluteUri}");
                progress("Routes are computed on demand. Press Ctrl+C to stop.");
                if (!noOpen && !_browser.TryOpen(server.Url.AbsoluteUri))
                {
                    _console.WriteErrorLine("Could not start a browser; open the address above manually.");
                }

                try
                {
                    await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Ctrl+C: stop serving and exit normally.
                }
            }

            progress("Stopped.");
            return ExitCodes.Success;
        }

        /// <summary>The overlay name of a command's result: the command without <c>run</c>, such as <c>shortest-path</c>.</summary>
        private static string OverlayName(string command) => command.StartsWith("run ", StringComparison.Ordinal) ? command[4..] : command;

        /// <summary>The input file comes either as the positional argument or with <c>--input</c>, exactly once.</summary>
        private static string ResolveViewInput(string? file, string? inputOption) => (file, inputOption) switch
        {
            (null, null) => throw CliException.Usage("Specify the input file, either as an argument or with --input."),
            (not null, not null) => throw CliException.Usage("Specify the input file either as an argument or with --input, not both."),
            _ => file ?? inputOption!,
        };

        private static GraphViewRenderer ParseRenderer(string renderer) => renderer.ToLowerInvariant() switch
        {
            "auto" => GraphViewRenderer.Automatic,
            "canvas" => GraphViewRenderer.Canvas,
            "webgl" => GraphViewRenderer.WebGL,
            _ => throw CliException.Usage("Renderer must be one of: auto, canvas, webgl."),
        };

        /// <summary>
        /// An explicit key must be present on every edge. Without one, the view uses <c>weight</c> when every edge
        /// carries a numeric value for it, and counts steps otherwise.
        /// </summary>
        private static Func<AttributedEdge, double>? ResolveViewWeight(GraphDocument graph, string? weightKey)
        {
            if (weightKey is not null)
            {
                return edge => ReadWeight(edge, weightKey);
            }

            var inferred = graph.InferWeightAttribute();
            return inferred is null ? null : edge => ReadWeight(edge, inferred);
        }
    }

    /// <summary>Unique overlay names: the first use of a name as is, later ones numbered from 2, as <c>highlight-2</c>.</summary>
    private sealed class OverlayNames
    {
        private readonly Dictionary<string, int> _uses = new(StringComparer.Ordinal);

        public string Next(string name)
        {
            var uses = _uses[name] = _uses.GetValueOrDefault(name) + 1;
            return uses == 1 ? name : $"{name}-{uses.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        }
    }
}
