using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static IEnumerable<Command> Heuristics(GraphCli.CommandRuntime runtime) => [Tour(runtime), Bisection(runtime)];

    private static Command Tour(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var start = Optional<string>("--start");
        var weightKey = Optional<string>("--weight-key");
        var json = Flag("--json");
        var command = new Command(
            "tour",
            "Find a short closed tour through every vertex of the undirected projection (traveling salesman heuristic).")
        {
            input, start, weightKey, json,
        };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunTour(
            parseResult.GetRequiredValue(input),
            parseResult.GetValue(start),
            parseResult.GetValue(weightKey),
            parseResult.GetValue(json),
            cancellationToken)));
        return command;
    }

    private static Command Bisection(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var seed = Optional<int?>("--seed");
        var weightKey = Optional<string>("--weight-key");
        var json = Flag("--json");
        var command = new Command(
            "bisection",
            "Split the vertices of the undirected projection into two halves with few edges between them (Kernighan-Lin).")
        {
            input, seed, weightKey, json,
        };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunBisection(
            parseResult.GetRequiredValue(input),
            parseResult.GetValue(seed),
            parseResult.GetValue(weightKey),
            parseResult.GetValue(json),
            cancellationToken)));
        return command;
    }
}
