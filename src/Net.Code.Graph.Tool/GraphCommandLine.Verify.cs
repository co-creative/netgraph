using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    /// <summary>
    /// <c>verify</c>: checks the certificate in a payload that a <c>run</c> command wrote with <c>--verify</c> against the
    /// graph, without running the algorithm again.
    /// </summary>
    private static Command Verify(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var payload = Required<string>("--payload", "The JSON a 'run' command wrote with '--verify --json', or '-' for standard input");
        var weightKey = WithDefault("--weight-key", "weight", "The weight attribute the run used");
        var capacityKey = WithDefault("--capacity-key", "capacity", "The capacity attribute 'run max-flow' used");
        var json = JsonFlag();
        var command = new Command(
            "verify",
            "Check a result payload's certificate against the graph with the library's checkers, without running the algorithm again.")
        {
            input, payload, weightKey, capacityKey, json,
        };
        command.SetAction(parseResult => runtime.Verify(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(payload),
            parseResult.GetRequiredValue(weightKey),
            parseResult.GetRequiredValue(capacityKey)));
        return command;
    }
}
