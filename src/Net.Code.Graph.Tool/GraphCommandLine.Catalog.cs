using System.CommandLine;
using Net.Code.Graph.Tool.Catalog;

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

    /// <summary>
    /// <c>solve</c>: a question key, the graph, and the inputs of every question as optional options with the names the
    /// <c>run</c> commands give them. Which inputs a question takes, and which it needs, is checked against the catalogue.
    /// </summary>
    private static Command Solve(GraphCli.CommandRuntime runtime)
    {
        var key = new Argument<string>("question") { Description = "The key of a question from 'graph questions', such as 'shortest-path'" };
        var input = Required<string>("--input");
        var explainOnly = Flag("--explain-only", "Measure the facts and choose the algorithm, without running it");
        var noVerify = Flag("--no-verify", "Run the chosen command without checking its result");
        var json = JsonFlag();
        var inputs = QuestionCatalog.Default.Questions
            .SelectMany(question => question.Inputs.Select(questionInput => (questionInput.Name, question.Key)))
            .GroupBy(pair => pair.Name, pair => pair.Key, StringComparer.Ordinal)
            .Select(group => Optional<string>("--" + group.Key, $"An input of: {string.Join(", ", group)}"))
            .ToArray();
        var command = new Command(
            "solve",
            "Answer a graph question: measure the facts that matter, choose the algorithm by fixed rules, say why, run it and check the result.")
        {
            key, input, explainOnly, noVerify, json,
        };
        foreach (var option in inputs.Concat(ViewOptions(supported: true)))
        {
            command.Add(option);
        }

        command.SetAction((parseResult, cancellationToken) => runtime.SolveAsync(
            Invocation(parseResult),
            new GraphCli.SolveRequest(
                parseResult.GetRequiredValue(key),
                parseResult.GetRequiredValue(input),
                inputs
                    .Select(option => (Name: option.Name[2..], Value: parseResult.GetValue(option)))
                    .Where(pair => pair.Value is not null)
                    .ToDictionary(pair => pair.Name, pair => pair.Value!, StringComparer.Ordinal),
                parseResult.GetValue(explainOnly),
                parseResult.GetValue(noVerify),
                ResultView(parseResult)),
            parseResult.RootCommandResult.Command,
            cancellationToken));
        return command;
    }
}
