using System.Text.Json;
using Cocona;
using Cocona.Builder;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    private static void AddCliqueCommands(ICoconaCommandsBuilder run, CommandRuntime runtime, CancellationToken cancellationToken)
    {
        run.AddCommand(
                "cliques",
                (string input, bool maximum = false, bool json = false) => runtime.RunCliques(input, maximum, json, cancellationToken))
            .WithDescription("List the maximal cliques of the undirected projection, largest first, or with --maximum only a largest one.");

        run.AddCommand(
                "vertex-cover",
                (string input, bool json = false) => runtime.RunVertexCover(input, json))
            .WithDescription("Find a vertex cover of the undirected projection, at most twice the size of the smallest.");
    }

    private sealed partial class CommandRuntime
    {
        public int RunCliques(string input, bool maximum, bool json, CancellationToken cancellationToken) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var undirected = AsUndirectedGraph(graph);
                IReadOnlyList<IReadOnlyList<string>> cliques = maximum
                    ? [[.. undirected.MaximumClique(cancellationToken)]]
                    : [.. undirected.MaximalCliques(cancellationToken)
                        .Select(clique => (IReadOnlyList<string>)[.. clique.Order(StringComparer.Ordinal)])
                        .OrderByDescending(clique => clique.Count)
                        .ThenBy(clique => string.Join("\n", clique), StringComparer.Ordinal)];
                if (maximum && cliques[0].Count == 0)
                {
                    cliques = [];
                }

                var result = new CliquesCommandResult { InputDirected = graph.IsDirected, Maximum = maximum, Cliques = cliques };
                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"cliqueCount: {result.Cliques.Count}");
                _console.WriteLine($"largest: {(result.Cliques.Count == 0 ? 0 : result.Cliques[0].Count)}");
                for (var i = 0; i < result.Cliques.Count; i++)
                {
                    _console.WriteLine($"clique[{i}]: {string.Join(", ", result.Cliques[i])}");
                }

                return ExitCodes.Success;
            });

        public int RunVertexCover(string input, bool json) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var cover = AsUndirectedGraph(graph).ApproximateMinimumVertexCover();
                var result = new VertexCoverCommandResult { InputDirected = graph.IsDirected, Vertices = [.. cover] };
                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"size: {result.Vertices.Count}");
                _console.WriteLine($"vertices: {string.Join(", ", result.Vertices)}");
                return ExitCodes.Success;
            });
    }

    private sealed class CliquesCommandResult
    {
        public required bool InputDirected { get; init; }

        public required bool Maximum { get; init; }

        public required IReadOnlyList<IReadOnlyList<string>> Cliques { get; init; }
    }

    private sealed class VertexCoverCommandResult
    {
        public required bool InputDirected { get; init; }

        public required IReadOnlyList<string> Vertices { get; init; }
    }
}
