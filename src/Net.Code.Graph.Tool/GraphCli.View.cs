using Net.Code.Graph.Serialization;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    private sealed partial class CommandRuntime
    {
        public int View(string? file, string? inputOption, string? output, bool noOpen, string? title, string? weightKey, string? vertexLabelKey) =>
            ExecuteCommon(() =>
            {
                var input = ResolveViewInput(file, inputOption);
                var graph = LoadGraph(input);
                var outputPath = Path.GetFullPath(output ?? Path.ChangeExtension(input, ".html"));
                var weight = ResolveViewWeight(graph, weightKey);
                var label = CreateVertexLabelSelector(graph.VertexAttributes, vertexLabelKey);
                var options = new GraphViewOptions<string, AttributedEdge>
                {
                    Title = title ?? Path.GetFileNameWithoutExtension(input),
                    VertexLabel = label is null ? null : vertex => label(vertex) ?? vertex,
                    EdgeWeight = weight,
                };

                var html = graph.IsDirected
                    ? GraphView.ToHtml(graph.DirectedGraph!, options)
                    : GraphView.ToHtml(graph.UndirectedGraph!, options);
                WriteTextFile(outputPath, html);
                _console.WriteLine($"Wrote '{outputPath}'.");

                if (!noOpen && !_browser.TryOpen(outputPath))
                {
                    _console.WriteErrorLine("Could not start a browser; open the file above manually.");
                }

                return ExitCodes.Success;
            });

        /// <summary>The input file comes either as the positional argument or with <c>--input</c>, exactly once.</summary>
        private static string ResolveViewInput(string? file, string? inputOption) => (file, inputOption) switch
        {
            (null, null) => throw new CliUsageException("Specify the input file, either as an argument or with --input."),
            (not null, not null) => throw new CliUsageException("Specify the input file either as an argument or with --input, not both."),
            _ => file ?? inputOption!,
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
