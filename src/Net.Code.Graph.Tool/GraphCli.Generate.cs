using System.Globalization;
using Cocona;
using Cocona.Builder;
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

    private static void AddGenerateCommands(ICoconaCommandsBuilder generate, CommandRuntime runtime)
    {
        generate.AddCommand(
                "path",
                (int vertices, bool directed = false, string? output = null, string graphName = "G") =>
                    directed
                        ? runtime.Generate(() => GraphGenerators.DirectedPath(vertices), output, graphName)
                        : runtime.Generate(() => GraphGenerators.Path(vertices), output, graphName))
            .WithDescription("Vertices 0 to n-1 in a line.");

        generate.AddCommand(
                "cycle",
                (int vertices, bool directed = false, string? output = null, string graphName = "G") =>
                    directed
                        ? runtime.Generate(() => GraphGenerators.DirectedCycle(vertices), output, graphName)
                        : runtime.Generate(() => GraphGenerators.Cycle(vertices), output, graphName))
            .WithDescription("A path closed into a ring.");

        generate.AddCommand(
                "complete",
                (int vertices, string? output = null, string graphName = "G") =>
                    runtime.Generate(() => GraphGenerators.Complete(vertices), output, graphName))
            .WithDescription("Every pair of vertices joined.");

        generate.AddCommand(
                "star",
                (int vertices, string? output = null, string graphName = "G") =>
                    runtime.Generate(() => GraphGenerators.Star(vertices), output, graphName))
            .WithDescription("Vertex 0 joined to every other vertex.");

        generate.AddCommand(
                "grid",
                (int rows, int columns, string? output = null, string graphName = "G") =>
                    runtime.Generate(() => GraphGenerators.Grid(rows, columns), output, graphName))
            .WithDescription("A rows-by-columns grid; the vertex in row r and column c is r*columns+c.");

        generate.AddCommand(
                "complete-bipartite",
                (int left, int right, string? output = null, string graphName = "G") =>
                    runtime.Generate(() => GraphGenerators.CompleteBipartite(left, right), output, graphName))
            .WithDescription("Every left vertex joined to every right vertex.");

        generate.AddCommand(
                "balanced-tree",
                (int branching, int height, string? output = null, string graphName = "G") =>
                    runtime.Generate(() => GraphGenerators.BalancedTree(branching, height), output, graphName))
            .WithDescription("A tree in which every vertex above the leaves has the same number of children.");

        generate.AddCommand(
                "erdos-renyi",
                (int vertices, double probability, bool directed = false, int? seed = null, string? output = null, string graphName = "G") =>
                    directed
                        ? runtime.Generate(() => GraphGenerators.RandomDirected(vertices, probability, seed), output, graphName)
                        : runtime.Generate(() => GraphGenerators.ErdosRenyi(vertices, probability, seed), output, graphName))
            .WithDescription("A random graph in which each pair of vertices is joined with the given probability.");

        generate.AddCommand(
                "random-dag",
                (int vertices, double probability, int? seed = null, string? output = null, string graphName = "G") =>
                    runtime.Generate(() => GraphGenerators.RandomDag(vertices, probability, seed), output, graphName))
            .WithDescription("A random directed acyclic graph: edges only from a lower to a higher vertex.");

        generate.AddCommand(
                "barabasi-albert",
                (int vertices, int edgesPerVertex, int? seed = null, string? output = null, string graphName = "G") =>
                    runtime.Generate(() => GraphGenerators.BarabasiAlbert(vertices, edgesPerVertex, seed), output, graphName))
            .WithDescription("A random scale-free graph: each new vertex joins vertices that already have many edges.");

        generate.AddCommand(
                "watts-strogatz",
                (int vertices, int neighbors, double rewiring, int? seed = null, string? output = null, string graphName = "G") =>
                    runtime.Generate(() => GraphGenerators.WattsStrogatz(vertices, neighbors, rewiring, seed), output, graphName))
            .WithDescription("A random small-world graph: a ring of near neighbors with some edges moved at random.");
    }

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
            throw new CliUsageException(reason.Contains("--" + option, StringComparison.Ordinal) ? reason : $"--{option}: {reason}");
        }
    }

    private static string FormatVertex(int vertex) => vertex.ToString(CultureInfo.InvariantCulture);

    private sealed partial class CommandRuntime
    {
        public int Generate(Func<UndirectedGraph<int, Edge<int>>> generate, string? output, string graphName) =>
            ExecuteCommon(() => WriteGenerated(
                DotSerializer.WriteUndirected(CreateGenerated(generate), FormatVertex, new DotWriteOptions<int, Edge<int>> { GraphName = graphName }),
                output));

        public int Generate(Func<DirectedAdjacencyGraph<int, Edge<int>>> generate, string? output, string graphName) =>
            ExecuteCommon(() => WriteGenerated(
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
