using System.Globalization;
using Net.Code.Graph.Serialization.Dot;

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
            ExecuteCommon(invocation, () => WriteGenerated(
                DotSerializer.WriteUndirected(CreateGenerated(generate), FormatVertex, new DotWriteOptions<int, Edge<int>> { GraphName = graphName }),
                output));

        public int Generate(Invocation invocation, Func<DirectedAdjacencyGraph<int, Edge<int>>> generate, string? output, string graphName) =>
            ExecuteCommon(invocation, () => WriteGenerated(
                DotSerializer.WriteDirected(CreateGenerated(generate), FormatVertex, new DotWriteOptions<int, Edge<int>> { GraphName = graphName }),
                output));

        /// <summary>Writes the DOT text to the output file, or to standard output, with nothing else, when there is none.</summary>
        private int WriteGenerated(string dot, string? output)
        {
            if (output is null)
            {
                _console.WriteLine(dot.TrimEnd());
                return ExitCodes.Success;
            }

            WriteTextFile(output, dot);
            _console.WriteLine($"Wrote '{Path.GetFullPath(output)}'.");
            return ExitCodes.Success;
        }
    }
}
