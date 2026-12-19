using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static IEnumerable<Command> Trees(GraphCli.CommandRuntime runtime) => [LowestCommonAncestor(runtime), RandomWalk(runtime), SpanningTree(runtime)];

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
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(root),
            parseResult.GetRequiredValue(first),
            parseResult.GetRequiredValue(second)));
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
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(start),
            parseResult.GetRequiredValue(steps),
            parseResult.GetValue(seed),
            parseResult.GetValue(weightKey)));
        return command;
    }

    private static Command SpanningTree(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var algorithm = WithDefault("--algorithm", "kruskal", "kruskal or prim");
        var weightKey = WithDefault("--weight-key", "weight", "The edge attribute with each edge's weight; when no edge has it, every edge weighs 1");
        var json = Flag("--json");
        var command = new Command(
            "spanning-tree",
            "Compute a minimum spanning forest of the undirected projection: one tree per connected component (Kruskal or Prim).")
        {
            input, algorithm, weightKey, json,
        };
        command.SetAction(parseResult => runtime.RunSpanningTree(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(algorithm),
            parseResult.GetRequiredValue(weightKey)));
        return command;
    }
}
