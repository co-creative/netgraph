using System.CommandLine;
using System.CommandLine.Invocation;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static Command View(GraphCli.CommandRuntime runtime)
    {
        var file = new Argument<string?>("file")
        {
            Description = "Graph file: GraphML, DOT, GML, JSON Graph Format or a CSV or TSV edge list; or use --input",
            Arity = ArgumentArity.ZeroOrOne,
        };
        var input = Optional<string>("--input", "Graph file, as for the other commands");
        var output = Optional<string>("--output");
        var noOpen = Flag("--no-open");
        var title = Optional<string>("--title");
        var weightKey = Optional<string>("--weight-key");
        var vertexLabelKey = Optional<string>("--vertex-label-key");
        var live = Flag("--live", "Serve the page from this machine and compute routes on demand, at any size, until Ctrl+C");
        var renderer = WithDefault("--renderer", "auto", "auto, canvas or webgl");
        var overlay = Repeatable("--overlay", "A JSON result of 'graph run' or 'graph solve' to draw over the graph, or '-' for standard input; may be repeated");
        var highlight = Repeatable("--highlight", "Vertices and edges to mark, such as 'A,B->C,D--E'; may be repeated");
        var command = new Command(
            "view",
            "Open an interactive view of the graph in the browser: layout, routes, components, influence and more.")
        {
            file, input, output, noOpen, title, weightKey, vertexLabelKey, live, renderer, overlay, highlight, JsonFlag(),
        };
        command.SetAction((parseResult, cancellationToken) => runtime.ViewAsync(
            Invocation(parseResult),
            new GraphCli.ViewRequest(
                parseResult.GetValue(file),
                parseResult.GetValue(input),
                parseResult.GetValue(output),
                parseResult.GetValue(noOpen),
                parseResult.GetValue(title),
                parseResult.GetValue(weightKey),
                parseResult.GetValue(vertexLabelKey),
                parseResult.GetValue(live),
                parseResult.GetRequiredValue(renderer),
                parseResult.GetValue(overlay) ?? [],
                parseResult.GetValue(highlight) ?? []),
            cancellationToken));
        return command;
    }

    private const string ViewName = "--view";

    /// <summary>
    /// The options of <c>--view</c>: the flag, and the <c>view</c> command's <c>--output</c>, <c>--no-open</c> and
    /// <c>--live</c>. On a command whose result has no overlay they are hidden, and <c>--view</c> is refused with the
    /// list of commands that have one.
    /// </summary>
    private static Option[] ViewOptions(bool supported) =>
    [
        new Option<bool>(ViewName) { Description = "Open the result over the graph in the viewer; see 'graph view'", Hidden = !supported },
        new Option<string>("--output") { Description = "With --view, the page to write; next to the input by default", Hidden = !supported },
        new Option<bool>("--no-open") { Description = "With --view, write the page without opening a browser", Hidden = !supported },
        new Option<bool>("--live") { Description = "With --view, serve the page from this machine until Ctrl+C", Hidden = !supported },
    ];

    /// <summary>Gives every <c>run</c> command the <c>--view</c> options and runs the view after the command.</summary>
    private static void AddView(Command run, GraphCli.CommandRuntime runtime)
    {
        foreach (var command in run.Subcommands)
        {
            foreach (var option in ViewOptions(GraphCli.ResultOverlays.Commands.Contains($"run {command.Name}")))
            {
                command.Add(option);
            }

            var action = command.Action!;
            command.SetAction((parseResult, cancellationToken) => runtime.RunWithViewAsync(
                Invocation(parseResult),
                ResultView(parseResult),
                () => action switch
                {
                    SynchronousCommandLineAction synchronous => Task.FromResult(synchronous.Invoke(parseResult)),
                    AsynchronousCommandLineAction asynchronous => asynchronous.InvokeAsync(parseResult, cancellationToken),
                    _ => throw new InvalidOperationException($"'{command.Name}' has an action of an unknown kind."),
                },
                cancellationToken));
        }
    }

    /// <summary>The values of the <c>--view</c> options of the parsed command.</summary>
    private static GraphCli.ResultViewRequest ResultView(ParseResult parseResult)
    {
        var options = parseResult.CommandResult.Command.Options;
        bool FlagValue(string name) => parseResult.GetValue(options.OfType<Option<bool>>().Single(option => option.Name == name));
        string? TextValue(string name) =>
            options.OfType<Option<string>>().FirstOrDefault(option => option.Name == name) is { } text ? parseResult.GetValue(text) : null;
        return new(
            FlagValue(ViewName),
            TextValue("--output"),
            FlagValue("--no-open"),
            FlagValue("--live"),
            TextValue("--input"),
            TextValue("--weight-key") ?? TextValue("--capacity-key"));
    }
}
