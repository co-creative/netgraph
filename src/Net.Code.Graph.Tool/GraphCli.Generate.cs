using System.Globalization;
using Net.Code.Graph.Serialization.Dot;

using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>The <c>graph generate</c> option for each parameter of <see cref="GraphGenerators"/>.</summary>
    private static readonly Dictionary<string, string> GeneratorOptions = new(StringComparer.Ordinal)
    {
        ["vertexCount"] = "vertices",
        ["rows"] = "rows",
        ["columns"] = "columns",
        ["leftCount"] = "left",
        ["rightCount"] = "right",
        ["branchingFactor"] = "branching",
        ["height"] = "height",
        ["edgeProbability"] = "probability",
        ["edgesPerVertex"] = "edges-per-vertex",
        ["nearestNeighbors"] = "neighbors",
        ["rewiringProbability"] = "rewiring",
    };

    /// <summary>
    /// Turns an argument error of a generator into a usage error that names the command-line option.
    /// </summary>
    private static T CreateGenerated<T>(Func<T> generate)
    {
        try
        {
            return generate();
        }
        catch (ArgumentOutOfRangeException exception) when (exception.ParamName is { } parameter && GeneratorOptions.TryGetValue(parameter, out var option))
        {
            var reason = exception.Message.Split(" (Parameter '", 2)[0].Replace(parameter, "--" + option, StringComparison.Ordinal);
            throw CliException.Usage(reason.Contains("--" + option, StringComparison.Ordinal) ? reason : $"--{option}: {reason}");
        }
    }

    private static string FormatVertex(int vertex) => vertex.ToString(CultureInfo.InvariantCulture);

    internal sealed partial class CommandRuntime
    {
        public int Generate(Invocation invocation, Func<UndirectedGraph<int, Edge<int>>> generate, string? output, string graphName) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = CreateGenerated(generate);
                var dot = DotSerializer.WriteUndirected(graph, FormatVertex, new DotWriteOptions<int, Edge<int>> { GraphName = graphName });
                return WriteGenerated(invocation, dot, graph.VertexCount, graph.EdgeCount, output);
            });

        public int Generate(Invocation invocation, Func<DirectedAdjacencyGraph<int, Edge<int>>> generate, string? output, string graphName) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = CreateGenerated(generate);
                var dot = DotSerializer.WriteDirected(graph, FormatVertex, new DotWriteOptions<int, Edge<int>> { GraphName = graphName });
                return WriteGenerated(invocation, dot, graph.VertexCount, graph.EdgeCount, output);
            });

        /// <summary>
        /// Writes the DOT text to the output file, or to standard output, with nothing else, when there is none; with
        /// <c>--json</c>, a <see cref="GraphTextPayload"/> instead of the text or the path.
        /// </summary>
        private int WriteGenerated(Invocation invocation, string dot, int vertexCount, int edgeCount, string? output)
        {
            string? outputPath = null;
            if (output is not null)
            {
                WriteTextFile(output, dot);
                outputPath = Path.GetFullPath(output);
            }

            if (invocation.Json)
            {
                WriteJson(invocation, new GraphTextPayload
                {
                    Format = "dot",
                    Text = dot,
                    VertexCount = vertexCount,
                    EdgeCount = edgeCount,
                    OutputPath = outputPath,
                });
            }
            else
            {
                _console.WriteLine(outputPath is null ? dot.TrimEnd() : $"Wrote '{outputPath}'.");
            }

            return ExitCodes.Success;
        }
    }
}
