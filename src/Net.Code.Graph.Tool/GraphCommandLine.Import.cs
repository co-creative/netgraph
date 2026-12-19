using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static Command Import(GraphCli.CommandRuntime runtime)
    {
        var import = new Command("import", "Turn data that is not a graph file into a graph.") { ImportDotnet(runtime) };
        ShowHelpWhenCalledAlone(import);
        return import;
    }

    private static Command ImportDotnet(GraphCli.CommandRuntime runtime)
    {
        var path = new Argument<string>("path") { Description = "A .sln, .slnx, .csproj, .fsproj or .vbproj file" };
        var packages = Flag("--packages", "Add package references as package vertices, with their versions");
        var to = WithDefault("--to", "dot", "dot, graphml, gml, json or edge-list");
        var output = Optional<string>("--output", "The file to write; standard output when left out");
        var verticesOutput = Optional<string>("--vertices-output", "With '--to edge-list', also write the vertex table with the project attributes");
        var json = JsonFlag();
        var command = new Command(
            "dotnet",
            "Read a .NET solution or project, without MSBuild, into a graph with an edge from each project to every project it references.")
        {
            path, packages, to, output, verticesOutput, json,
        };
        command.SetAction(parseResult => runtime.ImportDotnet(
            Invocation(parseResult),
            parseResult.GetRequiredValue(path),
            parseResult.GetValue(packages),
            parseResult.GetRequiredValue(to),
            parseResult.GetValue(output),
            parseResult.GetValue(verticesOutput)));
        return command;
    }
}
