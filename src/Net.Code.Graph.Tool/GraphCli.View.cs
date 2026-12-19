using Net.Code.Graph.Serialization;
using Net.Code.Graph.Visualization;

using Net.Code.Graph.Tool.Json;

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
        string Renderer);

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

                var graph = LoadGraph(invocation, input);
                var weight = ResolveViewWeight(graph, request.WeightKey);
                var label = CreateVertexLabelSelector(graph.VertexAttributes, request.VertexLabelKey);
                var options = new GraphViewOptions<string, AttributedEdge>
                {
                    Title = request.Title ?? (IsStandardInput(input) ? "graph" : Path.GetFileNameWithoutExtension(input)),
                    VertexLabel = label is null ? null : vertex => label(vertex) ?? vertex,
                    EdgeWeight = weight,
                    Renderer = renderer,
                };

                return request.Live
                    ? await ServeAsync(invocation, graph, options, request.NoOpen, cancellationToken).ConfigureAwait(false)
                    : WritePage(invocation, graph, options, Path.GetFullPath(OutputPathFor(input, request.Output, "html")), request.NoOpen);
            });

        private int WritePage(Invocation invocation, GraphDocument graph, GraphViewOptions<string, AttributedEdge> options, string outputPath, bool noOpen)
        {
            var html = graph.IsDirected
                ? GraphView.ToHtml(graph.DirectedGraph!, options)
                : GraphView.ToHtml(graph.UndirectedGraph!, options);
            WriteTextFile(outputPath, html);
            if (invocation.Json)
            {
                WriteJson(invocation, new ViewPayload { OutputPath = outputPath, Url = null });
            }
            else
            {
                _console.WriteLine($"Wrote '{outputPath}'.");
            }

            if (!noOpen && !_browser.TryOpen(outputPath))
            {
                _console.WriteErrorLine("Could not start a browser; open the file above manually.");
            }

            return ExitCodes.Success;
        }

        /// <summary>
        /// Serves the page with routes on demand until the command is cancelled (Ctrl+C). With <c>--json</c>, standard
        /// output gets only the <see cref="ViewPayload"/> with the address, and the progress lines go to standard error.
        /// </summary>
        private async Task<int> ServeAsync(Invocation invocation, GraphDocument graph, GraphViewOptions<string, AttributedEdge> options, bool noOpen, CancellationToken cancellationToken)
        {
            Action<string> progress = invocation.Json ? _console.WriteErrorLine : _console.WriteLine;
            var server = graph.IsDirected
                ? GraphViewServer.Start(graph.DirectedGraph!, options)
                : GraphViewServer.Start(graph.UndirectedGraph!, options);
            await using (server.ConfigureAwait(false))
            {
                if (invocation.Json)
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
}
