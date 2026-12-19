using System.CommandLine;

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
        var command = new Command(
            "view",
            "Open an interactive view of the graph in the browser: layout, routes, components, influence and more.")
        {
            file, input, output, noOpen, title, weightKey, vertexLabelKey, live, renderer, JsonFlag(),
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
                parseResult.GetRequiredValue(renderer)),
            cancellationToken));
        return command;
    }
}
