using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    private const string FamilyDot = "digraph { Ada -> Ben; Ada -> Cleo; Ben -> Dan; Ben -> Eve; Eve -> Gus; }";

    [Fact]
    public async Task Run_lowest_common_ancestor_prints_the_ancestor()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("family.dot", FamilyDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "lowest-common-ancestor", "--input", inputPath, "--root", "Ada", "--first", "Dan", "--second", "Gus"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("ancestor: Ben", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_lowest_common_ancestor_writes_null_for_a_vertex_outside_the_tree()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("family.dot", FamilyDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "lowest-common-ancestor", "--input", inputPath, "--root", "Ben", "--first", "Dan", "--second", "Cleo", "--json"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("ancestor").ValueKind);
    }

    [Theory]
    [InlineData("digraph { a -> b; b -> a; }", "a")]
    [InlineData("digraph { a -> b; }", "x")]
    public async Task Run_lowest_common_ancestor_reports_a_non_tree_or_a_missing_vertex(string dot, string root)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("input.dot", dot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "lowest-common-ancestor", "--input", inputPath, "--root", root, "--first", "a", "--second", "b"], console, new FakeProcessRunner());

        Assert.Equal(4, exitCode);
        Assert.NotEmpty(console.ErrorLines);
    }

    [Fact]
    public async Task Run_random_walk_is_reproducible_with_a_seed()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("ring.dot", "graph { a -- b; b -- c; c -- d; d -- a; }");
        var first = new RecordingConsole();
        var second = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "random-walk", "--input", inputPath, "--start", "a", "--steps", "20", "--seed", "4", "--json"], first, new FakeProcessRunner());
        await GraphCli.RunAsync(["run", "random-walk", "--input", inputPath, "--start", "a", "--steps", "20", "--seed", "4", "--json"], second, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Equal(first.OutputText, second.OutputText);
        using var document = JsonDocument.Parse(first.OutputText);
        Assert.Equal(21, document.RootElement.GetProperty("vertices").GetArrayLength());
    }

    [Fact]
    public async Task Run_random_walk_follows_weights_and_stops_at_a_dead_end()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("fork.dot", "digraph { a -> b [weight=0]; a -> c [weight=2]; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "random-walk", "--input", inputPath, "--start", "a", "--steps", "5", "--weight-key", "weight"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("walk: a -> c", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("steps: 1", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_random_walk_rejects_an_unknown_start_and_negative_steps()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("pair.dot", "graph { a -- b; }");

        var unknown = await GraphCli.RunAsync(["run", "random-walk", "--input", inputPath, "--start", "x"], new RecordingConsole(), new FakeProcessRunner());
        var negative = await GraphCli.RunAsync(["run", "random-walk", "--input", inputPath, "--start", "a", "--steps", "-1"], new RecordingConsole(), new FakeProcessRunner());

        Assert.Equal(4, unknown);
        Assert.Equal(1, negative);
    }
}
