using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    /// <summary>The default of <c>--time-limit</c>: the hard problems behind these commands may never finish.</summary>
    private const double DefaultTimeLimitSeconds = 10;

    private static IEnumerable<Command> ExactSearches(GraphCli.CommandRuntime runtime)
    {
        var weightKey = Optional<string>("--weight-key", "The edge attribute with a non-negative length; every edge counts 1 when left out");
        var tour = Limited(
            "optimal-tour",
            "Find the shortest closed tour through every vertex of the undirected projection, or the best one within the limits.",
            (parseResult, request, cancellationToken) => runtime.RunOptimalTour(Invocation(parseResult), request, parseResult.GetValue(weightKey), cancellationToken));
        tour.Add(weightKey);
        return
        [
            Limited(
                "minimum-coloring",
                "Find the fewest colors for the undirected projection, or the best coloring within the limits.",
                (parseResult, request, cancellationToken) => runtime.RunMinimumColoring(Invocation(parseResult), request, cancellationToken)),
            Limited(
                "hamiltonian-cycle",
                "Find a cycle through every vertex exactly once, or prove that there is none, within the limits.",
                (parseResult, request, cancellationToken) => runtime.RunHamiltonianCycle(Invocation(parseResult), request, cancellationToken)),
            tour,
        ];
    }

    /// <summary>A command that answers a hard problem exactly, with the limits after which it settles for less.</summary>
    private static Command Limited(string name, string description, Func<ParseResult, GraphCli.ExactRequest, CancellationToken, int> run)
    {
        var input = Required<string>("--input");
        var timeLimit = WithDefault("--time-limit", DefaultTimeLimitSeconds, "The most seconds to search; then the best answer so far is printed");
        var maxSteps = Optional<int?>("--max-steps", "The most search steps, for an answer that does not depend on the speed of the machine");
        var json = Flag("--json");
        var command = new Command(name, description) { input, timeLimit, maxSteps, json };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(run(
            parseResult,
            new GraphCli.ExactRequest(parseResult.GetRequiredValue(input), parseResult.GetRequiredValue(timeLimit), parseResult.GetValue(maxSteps)),
            cancellationToken)));
        return command;
    }
}
