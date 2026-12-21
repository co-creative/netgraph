using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    [Test]
    public async Task Generate_writes_dot_to_standard_output_without_output_option()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["generate", "path", "--vertices", "3"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();
        await Assert.That(console.OutputText).StartsWith("graph \"G\" {");
        await Assert.That(console.OutputText).Contains("\"0\" -- \"1\";");
        await Assert.That(console.OutputText).Contains("\"1\" -- \"2\";");
        await Assert.That(console.OutputText).DoesNotContain("Wrote");
    }

    [Test]
    public async Task Generate_grid_writes_a_file_that_inspect_reads_back()
    {
        using var temp = new TempDirectory();
        var outputPath = temp.GetPath("grid.dot");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["generate", "grid", "--rows", "3", "--columns", "4", "--output", outputPath],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("Wrote");
        var summary = await InspectAsync(outputPath);
        await Assert.That(summary.GetProperty("isDirected").GetBoolean()).IsFalse();
        await Assert.That(summary.GetProperty("vertexCount").GetInt32()).IsEqualTo(12);
        await Assert.That(summary.GetProperty("edgeCount").GetInt32()).IsEqualTo(17);
    }

    [Test]
    public async Task Generate_keeps_vertices_without_edges()
    {
        using var temp = new TempDirectory();
        var outputPath = temp.GetPath("empty.dot");

        var exitCode = await GraphCli.RunAsync(
            ["generate", "erdos-renyi", "--vertices", "5", "--probability", "0", "--output", outputPath],
            new RecordingConsole(),
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        var summary = await InspectAsync(outputPath);
        await Assert.That(summary.GetProperty("vertexCount").GetInt32()).IsEqualTo(5);
        await Assert.That(summary.GetProperty("edgeCount").GetInt32()).IsEqualTo(0);
    }

    [Test]
    [Arguments("erdos-renyi", "--vertices", "50", "--probability", "0.1")]
    [Arguments("erdos-renyi", "--vertices", "50", "--probability", "0.1", "--directed")]
    [Arguments("random-dag", "--vertices", "50", "--probability", "0.1")]
    [Arguments("barabasi-albert", "--vertices", "50", "--edges-per-vertex", "2")]
    [Arguments("watts-strogatz", "--vertices", "50", "--neighbors", "4", "--rewiring", "0.2")]
    public async Task Generate_with_the_same_seed_prints_the_same_graph(string family, params string[] options)
    {
        var first = new RecordingConsole();
        var second = new RecordingConsole();

        var firstExitCode = await GraphCli.RunAsync(["generate", family, .. options, "--seed", "7"], first, new FakeProcessRunner());
        var secondExitCode = await GraphCli.RunAsync(["generate", family, .. options, "--seed", "7"], second, new FakeProcessRunner());

        await Assert.That(firstExitCode).IsEqualTo(0);
        await Assert.That(secondExitCode).IsEqualTo(0);
        await Assert.That(second.OutputText).IsEqualTo(first.OutputText);
        await Assert.That(first.OutputText.Replace("->", "--", StringComparison.Ordinal)).Contains("--");
    }

    [Test]
    public async Task Generate_seeded_output_matches_the_library()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["generate", "erdos-renyi", "--vertices", "6", "--probability", "0.4", "--seed", "1"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        var edges = GraphGenerators.ErdosRenyi(6, 0.4, seed: 1).Edges;
        foreach (var edge in edges)
        {
            await Assert.That(console.OutputText).Contains($"\"{edge.Source}\" -- \"{edge.Target}\";");
        }
        await Assert.That(console.OutputText.Split('\n').Count(line => line.Contains(" -- ", StringComparison.Ordinal))).IsEqualTo(edges.Count);
    }

    [Test]
    [Arguments("path", "--vertices", "4", "--directed")]
    [Arguments("cycle", "--vertices", "4", "--directed")]
    [Arguments("random-dag", "--vertices", "10", "--probability", "0.5", "--seed", "3")]
    public async Task Generate_directed_families_write_a_digraph(string family, params string[] options)
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["generate", family, .. options], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).StartsWith("digraph \"G\" {");
    }

    [Test]
    [Arguments("--vertices", "cycle", "--vertices", "2")]
    [Arguments("--branching", "balanced-tree", "--branching", "0", "--height", "3")]
    [Arguments("--probability", "erdos-renyi", "--vertices", "5", "--probability", "1.5")]
    [Arguments("--vertices", "barabasi-albert", "--vertices", "3", "--edges-per-vertex", "3")]
    [Arguments("--neighbors", "watts-strogatz", "--vertices", "10", "--neighbors", "3", "--rewiring", "0.1")]
    public async Task Generate_with_an_invalid_value_is_a_usage_error_naming_the_option(string option, string family, params string[] options)
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["generate", family, .. options], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.OutputLines).IsEmpty();
        await Assert.That(console.ErrorText).Contains(option);
    }

    private static async Task<JsonElement> InspectAsync(string path)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(["inspect", "--input", path, "--json"], console, new FakeProcessRunner());
        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        return document.RootElement.Clone();
    }
}
