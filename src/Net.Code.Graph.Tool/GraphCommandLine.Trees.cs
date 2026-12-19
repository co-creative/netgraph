using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static IEnumerable<Command> Trees(GraphCli.CommandRuntime runtime) => [LowestCommonAncestor(runtime), RandomWalk(runtime)];

    private static Command LowestCommonAncestor(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var root = Required<string>("--root");
        var first = Required<string>("--first");
        var second = Required<string>("--second");
        var json = Flag("--json");
        var command = new Command(
            "lowest-common-ancestor",
            "Find the deepest vertex that has two given vertices below it, in the tree below a root.")
        {
            input, root, first, second, json,
        };
        command.SetAction(parseResult => runtime.RunLowestCommonAncestor(
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(root),
            parseResult.GetRequiredValue(first),
            parseResult.GetRequiredValue(second),
            parseResult.GetValue(json)));
        return command;
    }

    private static Command RandomWalk(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var start = Required<string>("--start");
        var steps = WithDefault("--steps", 10);
        var seed = Optional<int?>("--seed");
        var weightKey = Optional<string>("--weight-key");
        var json = Flag("--json");
        var command = new Command(
            "random-walk",
            "Walk from a vertex along randomly chosen edges, optionally in proportion to an edge weight.")
        {
            input, start, steps, seed, weightKey, json,
        };
        command.SetAction(parseResult => runtime.RunRandomWalk(
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(start),
            parseResult.GetRequiredValue(steps),
            parseResult.GetValue(seed),
            parseResult.GetValue(weightKey),
            parseResult.GetValue(json)));
        return command;
    }
}
