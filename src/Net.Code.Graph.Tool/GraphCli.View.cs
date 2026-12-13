using System.Globalization;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    private const string DefaultWeightKey = "weight";

    private sealed partial class CommandRuntime
    {
        public int View(string input, string? output, bool noOpen, string? title, string? weightKey, string? vertexLabelKey) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var outputPath = Path.GetFullPath(output ?? Path.ChangeExtension(input, ".html"));
                var weight = ResolveViewWeight(graph, weightKey);
                var label = CreateVertexLabelSelector(graph.VertexDataById, vertexLabelKey);
                var options = new GraphViewOptions<string, CliEdge>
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

        /// <summary>
        /// An explicit key must be present on every edge. Without one, the view uses <c>weight</c> when every edge
        /// carries a numeric value for it, and counts steps otherwise.
        /// </summary>
        private static Func<CliEdge, double>? ResolveViewWeight(LoadedGraph graph, string? weightKey)
        {
            if (weightKey is not null)
            {
                return edge => ReadWeight(edge, weightKey);
            }

            var edges = graph.Edges.ToList();
            var allWeighted = edges.Count > 0 && edges.TrueForAll(edge =>
                edge.Data.TryGetValue(DefaultWeightKey, out var raw) &&
                double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
                double.IsFinite(value));
            return allWeighted ? edge => ReadWeight(edge, DefaultWeightKey) : null;
        }
    }
}
