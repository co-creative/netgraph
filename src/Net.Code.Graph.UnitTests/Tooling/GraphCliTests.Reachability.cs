using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    private const string TwoCyclesDot = "digraph { a -> b; b -> a; b -> c; a -> c; c -> d; d -> c; d -> e; }";

    private const string ShortcutsDot = "digraph { a -> b; b -> c; a -> c; c -> d; a -> d; }";

    [Fact]
    public async Task Run_condensation_lists_components_and_the_edges_between_them()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cycles.dot", TwoCyclesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "condensation", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("componentCount: 3", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("component[0]: a, b", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("component[1]: c, d", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("0 -> 1 (2 edges)", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("1 -> 2 (1 edge)", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_condensation_writes_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cycles.dot", TwoCyclesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "condensation", "--input", inputPath, "--json"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(3, document.RootElement.GetProperty("components").GetArrayLength());
        var edges = document.RootElement.GetProperty("edges").EnumerateArray().ToArray();
        Assert.Equal([2, 1], edges.Select(edge => edge.GetProperty("edgeCount").GetInt32()));
    }

    [Fact]
    public async Task Run_transitive_closure_marks_added_edges()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("chain.dot", "digraph { a -> b; b -> c; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-closure", "--input", inputPath, "--json"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var edges = document.RootElement.GetProperty("edges").EnumerateArray()
            .Select(edge => $"{edge.GetProperty("source").GetString()}{edge.GetProperty("target").GetString()}{(edge.TryGetProperty("added", out _) ? "+" : string.Empty)}")
            .ToArray();
        Assert.Equal(["ab", "ac+", "bc"], edges);
    }

    [Fact]
    public async Task Run_transitive_closure_prints_one_line_per_edge()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("chain.dot", "digraph { a -> b; b -> c; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-closure", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("addedCount: 1", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("a -> c (added)", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_transitive_reduction_lists_kept_and_removed_edges()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("shortcuts.dot", ShortcutsDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-reduction", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("keptCount: 3", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("a -> c (removed)", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("a -> d (removed)", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_transitive_reduction_writes_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("shortcuts.dot", ShortcutsDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-reduction", "--input", inputPath, "--json"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(3, document.RootElement.GetProperty("kept").GetArrayLength());
        Assert.Equal(2, document.RootElement.GetProperty("removed").GetArrayLength());
    }

    [Theory]
    [InlineData("digraph { a -> b; b -> a; }")]
    [InlineData("graph { a -- b; }")]
    public async Task Run_transitive_reduction_rejects_cycles_and_undirected_input(string dot)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("input.dot", dot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-reduction", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(4, exitCode);
        Assert.NotEmpty(console.ErrorLines);
    }

    [Theory]
    [InlineData("digraph { a -> b; b -> c; c -> a; }", true, "a -> b -> c -> a")]
    [InlineData("digraph { a -> b; c -> b; }", false, "")]
    [InlineData("graph { a -- b; c -- b; }", true, "a -> b -> c")]
    public async Task Run_eulerian_follows_edge_directions_on_directed_input(string dot, bool hasPath, string path)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("walk.dot", dot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "eulerian", "--input", inputPath, "--json"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(hasPath, document.RootElement.GetProperty("hasEulerianPath").GetBoolean());
        Assert.Equal(path, string.Join(" -> ", document.RootElement.GetProperty("path").EnumerateArray().Select(vertex => vertex.GetString())));
    }

    [Fact]
    public async Task Run_eulerian_prints_the_path()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("walk.dot", "digraph { a -> b; b -> a; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "eulerian", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("hasEulerianCircuit: true", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("path: a -> b -> a", console.OutputText, StringComparison.Ordinal);
    }
}
