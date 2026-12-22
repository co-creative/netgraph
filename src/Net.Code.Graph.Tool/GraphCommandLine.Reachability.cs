using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static IEnumerable<Command> Reachability(GraphCli.CommandRuntime runtime) =>
    [
        InputCommand(
            "condensation",
            "Condense every strongly connected component into one vertex and list the edges between components.",
            runtime.RunCondensation),
        InputCommand(
            "transitive-closure",
            "List an edge for every pair of vertices joined by a path, marking the edges the graph does not have.",
            runtime.RunTransitiveClosure),
        InputCommand(
            "transitive-reduction",
            "Keep the fewest edges of a directed acyclic graph that preserve reachability, and list the edges left out.",
            runtime.RunTransitiveReduction),
        InputCommand(
            "eulerian",
            "Find a walk that uses every edge exactly once, along the arrows on a directed graph.",
            runtime.RunEulerian),
        InputCommand(
            "trail-cover",
            "Cover the graph with the fewest walks that together use every edge exactly once.",
            runtime.RunTrailCover),
        MergePaths(runtime),
    ];

    private static Command MergePaths(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var keepKey = Required<string>("--keep-key");
        keepKey.Description = "The vertex attribute that is true or 1 on the vertices to keep";
        var json = Flag("--json");
        var command = new Command(
            "merge-paths",
            "Hide vertices of a directed graph, with one edge for every path between kept vertices that passes only hidden ones.")
        {
            input, keepKey, json,
        };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunMergePaths(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(keepKey),
            cancellationToken)));
        return command;
    }
}
