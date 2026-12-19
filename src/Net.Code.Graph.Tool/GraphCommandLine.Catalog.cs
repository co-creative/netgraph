using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static Command Questions(GraphCli.CommandRuntime runtime)
    {
        var key = new Argument<string?>("question")
        {
            Description = "The key of one question, such as 'shortest-path'; leave it out to list every question",
            Arity = ArgumentArity.ZeroOrOne,
        };
        var json = JsonFlag();
        var command = new Command("questions", "List the graph questions the tool can answer, or show one with its inputs and candidate commands.")
        {
            key, json,
        };
        command.SetAction(parseResult => runtime.Questions(Invocation(parseResult), parseResult.GetValue(key)));
        return command;
    }
}
