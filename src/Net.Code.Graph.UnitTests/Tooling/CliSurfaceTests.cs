using System.CommandLine;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed class CliSurfaceTests
{
    /// <summary>
    /// The 1.0.0 surface, taken from the Cocona build before the switch to System.CommandLine. Never regenerate it. Its
    /// descriptions are history, not a contract: help text may change, everything else is frozen.
    /// </summary>
    private static readonly string SnapshotPath = Path.Combine(AppContext.BaseDirectory, "Tooling", "CliSurface.1.0.0.json");

    [Fact]
    public void Command_tree_keeps_every_command_option_argument_and_default_of_1_0_0()
    {
        var snapshot = CliSurface.FromJson(File.ReadAllText(SnapshotPath));
        var current = CliSurface.FromCommandLine(CreateTree());

        var problems = CliSurface.BreakingChanges(snapshot, current);
        if (problems.Count > 0)
        {
            File.WriteAllText(Path.ChangeExtension(SnapshotPath, ".actual.json"), current.ToJson());
        }

        Assert.Empty(problems);
    }

    [Fact]
    public void Run_commands_list_their_options_with_defaults()
    {
        var run = CreateTree().Subcommands.Single(command => command.Name == "run");

        var shortestPath = run.Subcommands.Single(command => command.Name == "shortest-path");
        var algorithm = shortestPath.Options.Single(option => option.Name == "--algorithm");
        var input = shortestPath.Options.Single(option => option.Name == "--input");

        Assert.Contains(run.Subcommands, command => command.Name == "pagerank");
        Assert.Contains(run.Subcommands, command => command.Name == "eulerian");
        Assert.Equal("dijkstra", algorithm.GetDefaultValue());
        Assert.True(input.Required);
        Assert.All(run.Subcommands, command => Assert.NotNull(command.Action));
    }

    [Fact]
    public void Breaking_changes_ignore_additions_and_report_changed_defaults_and_new_required_options()
    {
        var baseline = Surface(Option("--kind", required: false, "weak"));

        var added = new CliSurface([
            .. Surface(Option("--kind", required: false, "weak"), Option("--format", required: false, "text")).Commands,
            new CliSurfaceCommand("run later", null, [], [], [])]);
        var changed = Surface(Option("--kind", required: false, "strong"), Option("--format", required: true, null));

        Assert.Empty(CliSurface.BreakingChanges(baseline, added));
        Assert.Equal(2, CliSurface.BreakingChanges(baseline, changed).Count);
        Assert.Single(CliSurface.BreakingChanges(baseline, new CliSurface([])));
    }

    [Fact]
    public void Breaking_changes_ignore_changed_descriptions_of_commands_options_and_arguments()
    {
        var baseline = new CliSurface([
            new CliSurfaceCommand(
                "convert",
                "Convert a graph between GraphML, DOT and GML.",
                [],
                [new CliSurfaceArgument("file", "string", Required: false, null, "Graph file: GraphML, DOT or GML")],
                [new CliSurfaceOption("--to", [], "string", Required: false, "dot", "dot, graphml or gml")])]);
        var reworded = new CliSurface([
            new CliSurfaceCommand(
                "convert",
                "Convert a graph between GraphML, DOT, GML, JSON Graph Format and edge lists.",
                [],
                [new CliSurfaceArgument("file", "string", Required: false, null, "Graph file in any supported format")],
                [new CliSurfaceOption("--to", [], "string", Required: false, "dot", "dot, graphml, gml, json or edge-list")])]);

        Assert.Empty(CliSurface.BreakingChanges(baseline, reworded));
    }

    [Fact]
    public void Breaking_changes_still_report_a_changed_default_type_requiredness_alias_or_argument_with_a_new_description()
    {
        var baseline = new CliSurface([
            new CliSurfaceCommand(
                "convert",
                "Convert.",
                ["c"],
                [new CliSurfaceArgument("file", "string", Required: false, null, "Graph file")],
                [new CliSurfaceOption("--to", ["-t"], "string", Required: false, "dot", "Format")])]);
        var changed = new CliSurface([
            new CliSurfaceCommand(
                "convert",
                "Convert, reworded.",
                [],
                [new CliSurfaceArgument("file", "int", Required: true, null, "Graph file, reworded")],
                [new CliSurfaceOption("--to", [], "int", Required: true, "graphml", "Format, reworded")])]);

        var problems = CliSurface.BreakingChanges(baseline, changed);

        Assert.Equal(3, problems.Count);
        Assert.Contains(problems, problem => problem.Contains("lost its alias 'c'", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.Contains("has argument", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.Contains("has option '--to' (int, required", StringComparison.Ordinal));
    }

    private static RootCommand CreateTree() =>
        GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());

    private static CliSurface Surface(params CliSurfaceOption[] options) =>
        new([new CliSurfaceCommand("run components", "Components.", [], [], options)]);

    private static CliSurfaceOption Option(string name, bool required, string? defaultValue) =>
        new(name, [], "string", required, defaultValue, null);
}
