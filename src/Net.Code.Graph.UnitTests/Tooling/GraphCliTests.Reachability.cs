using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    private const string TwoCyclesDot = "digraph { a -> b; b -> a; b -> c; a -> c; c -> d; d -> c; d -> e; }";

    private const string ShortcutsDot = "digraph { a -> b; b -> c; a -> c; c -> d; a -> d; }";

    [Test]
    public async Task Run_condensation_lists_components_and_the_edges_between_them()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cycles.dot", TwoCyclesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "condensation", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("componentCount: 3");
        await Assert.That(console.OutputText).Contains("component[0]: a, b");
        await Assert.That(console.OutputText).Contains("component[1]: c, d");
        await Assert.That(console.OutputText).Contains("0 -> 1 (2 edges)");
        await Assert.That(console.OutputText).Contains("1 -> 2 (1 edge)");
    }

    [Test]
    public async Task Run_condensation_writes_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cycles.dot", TwoCyclesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "condensation", "--input", inputPath, "--json"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("components").GetArrayLength()).IsEqualTo(3);
        var edges = document.RootElement.GetProperty("edges").EnumerateArray().ToArray();
        await Assert.That(edges.Select(edge => edge.GetProperty("edgeCount").GetInt32())).IsEquivalentTo([2, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_transitive_closure_marks_added_edges()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("chain.dot", "digraph { a -> b; b -> c; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-closure", "--input", inputPath, "--json"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var edges = document.RootElement.GetProperty("edges").EnumerateArray()
            .Select(edge => $"{edge.GetProperty("source").GetString()}{edge.GetProperty("target").GetString()}{(edge.TryGetProperty("added", out _) ? "+" : string.Empty)}")
            .ToArray();
        await Assert.That(edges).IsEquivalentTo(["ab", "ac+", "bc"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_transitive_closure_prints_one_line_per_edge()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("chain.dot", "digraph { a -> b; b -> c; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-closure", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("addedCount: 1");
        await Assert.That(console.OutputText).Contains("a -> c (added)");
    }

    [Test]
    public async Task Run_transitive_reduction_lists_kept_and_removed_edges()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("shortcuts.dot", ShortcutsDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-reduction", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("keptCount: 3");
        await Assert.That(console.OutputText).Contains("a -> c (removed)");
        await Assert.That(console.OutputText).Contains("a -> d (removed)");
    }

    [Test]
    public async Task Run_transitive_reduction_writes_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("shortcuts.dot", ShortcutsDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-reduction", "--input", inputPath, "--json"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("kept").GetArrayLength()).IsEqualTo(3);
        await Assert.That(document.RootElement.GetProperty("removed").GetArrayLength()).IsEqualTo(2);
    }

    [Test]
    [Arguments("digraph { a -> b; b -> a; }")]
    [Arguments("graph { a -- b; }")]
    public async Task Run_transitive_reduction_rejects_cycles_and_undirected_input(string dot)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("input.dot", dot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "transitive-reduction", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(console.ErrorLines).IsNotEmpty();
    }

    [Test]
    [Arguments("digraph { a -> b; b -> c; c -> a; }", true, "a -> b -> c -> a")]
    [Arguments("digraph { a -> b; c -> b; }", false, "")]
    [Arguments("graph { a -- b; c -- b; }", true, "a -> b -> c")]
    public async Task Run_eulerian_follows_edge_directions_on_directed_input(string dot, bool hasPath, string path)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("walk.dot", dot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "eulerian", "--input", inputPath, "--json"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("hasEulerianPath").GetBoolean()).IsEqualTo(hasPath);
        await Assert.That(string.Join(" -> ", document.RootElement.GetProperty("path").EnumerateArray().Select(vertex => vertex.GetString()))).IsEqualTo(path);
    }

    [Test]
    public async Task Run_eulerian_prints_the_path()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("walk.dot", "digraph { a -> b; b -> a; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "eulerian", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("hasEulerianCircuit: true");
        await Assert.That(console.OutputText).Contains("path: a -> b -> a");
    }
}
