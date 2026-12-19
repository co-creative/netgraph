using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static IEnumerable<Command> Flows(GraphCli.CommandRuntime runtime) =>
        [MaxFlow(runtime), BipartiteMatching(runtime), AllPairs(runtime), Assignment(runtime)];

    private static Command MaxFlow(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var source = Required<string>("--source");
        var target = Required<string>("--target");
        var capacityKey = WithDefault("--capacity-key", "capacity", "The edge attribute with each edge's non-negative capacity");
        var json = Flag("--json");
        var command = new Command(
            "max-flow",
            "Compute a maximum flow from a source to a target of a directed graph, and a minimum cut (Edmonds-Karp).")
        {
            input, source, target, capacityKey, json,
        };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunMaxFlow(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(source),
            parseResult.GetRequiredValue(target),
            parseResult.GetRequiredValue(capacityKey),
            cancellationToken)));
        return command;
    }

    private static Command BipartiteMatching(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var leftKey = Optional<string>(
            "--left-key",
            "The vertex attribute that is 'true' or '1' on the left side; without it, the bipartite test chooses the sides");
        var json = Flag("--json");
        var command = new Command(
            "bipartite-matching",
            "Compute a maximum matching of the undirected projection of a bipartite graph, and a vertex cover of the same size (Hopcroft-Karp).")
        {
            input, leftKey, json,
        };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunBipartiteMatching(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetValue(leftKey),
            cancellationToken)));
        return command;
    }

    private static Command AllPairs(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var algorithm = WithDefault("--algorithm", "floyd-warshall", "floyd-warshall or johnson");
        var weightKey = WithDefault("--weight-key", "weight");
        var maxVertices = WithDefault("--max-vertices", 500, "The largest graph to answer; the output has a distance for every pair of vertices");
        var json = Flag("--json");
        var command = new Command(
            "all-pairs",
            "Compute the shortest distance between every pair of vertices (Floyd-Warshall or Johnson), or find a negative cycle.")
        {
            input, algorithm, weightKey, maxVertices, json,
        };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunAllPairs(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(algorithm),
            parseResult.GetRequiredValue(weightKey),
            parseResult.GetRequiredValue(maxVertices),
            cancellationToken)));
        return command;
    }

    private static Command Assignment(GraphCli.CommandRuntime runtime)
    {
        var matrix = Required<string>(
            "--matrix",
            "A CSV cost matrix: a header row of column names, then a row name and a number per column on each line; '-' reads standard input");
        var maximize = Flag("--maximize", "Find the assignment with the highest total instead of the lowest");
        var json = Flag("--json");
        var command = new Command(
            "assignment",
            "Assign the rows of a cost matrix to different columns at the lowest total cost (Hungarian algorithm).")
        {
            matrix, maximize, json,
        };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunAssignment(
            Invocation(parseResult),
            parseResult.GetRequiredValue(matrix),
            parseResult.GetValue(maximize),
            cancellationToken)));
        return command;
    }
}
