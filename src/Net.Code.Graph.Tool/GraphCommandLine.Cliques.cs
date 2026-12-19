using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static IEnumerable<Command> Cliques(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var maximum = Flag("--maximum");
        var json = Flag("--json");
        var cliques = new Command(
            "cliques",
            "List the maximal cliques of the undirected projection, largest first, or with --maximum only a largest one.")
        {
            input, maximum, json,
        };
        cliques.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunCliques(
            parseResult.GetRequiredValue(input),
            parseResult.GetValue(maximum),
            parseResult.GetValue(json),
            cancellationToken)));

        return
        [
            cliques,
            InputCommand(
                "vertex-cover",
                "Find a vertex cover of the undirected projection, at most twice the size of the smallest.",
                runtime.RunVertexCover),
        ];
    }
}
