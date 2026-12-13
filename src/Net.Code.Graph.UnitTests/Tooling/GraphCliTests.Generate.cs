using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    [Fact]
    public async Task Generate_writes_dot_to_standard_output_without_output_option()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["generate", "path", "--vertices", "3"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);
        Assert.StartsWith("graph \"G\" {", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("\"0\" -- \"1\";", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("\"1\" -- \"2\";", console.OutputText, StringComparison.Ordinal);
        Assert.DoesNotContain("Wrote", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_grid_writes_a_file_that_inspect_reads_back()
    {
        using var temp = new TempDirectory();
        var outputPath = temp.GetPath("grid.dot");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["generate", "grid", "--rows", "3", "--columns", "4", "--output", outputPath],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("Wrote", console.OutputText, StringComparison.Ordinal);
        var summary = await InspectAsync(outputPath);
        Assert.False(summary.GetProperty("isDirected").GetBoolean());
        Assert.Equal(12, summary.GetProperty("vertexCount").GetInt32());
        Assert.Equal(17, summary.GetProperty("edgeCount").GetInt32());
    }

    [Fact]
    public async Task Generate_keeps_vertices_without_edges()
    {
        using var temp = new TempDirectory();
        var outputPath = temp.GetPath("empty.dot");

        var exitCode = await GraphCli.RunAsync(
            ["generate", "erdos-renyi", "--vertices", "5", "--probability", "0", "--output", outputPath],
            new RecordingConsole(),
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        var summary = await InspectAsync(outputPath);
        Assert.Equal(5, summary.GetProperty("vertexCount").GetInt32());
        Assert.Equal(0, summary.GetProperty("edgeCount").GetInt32());
    }

    [Theory]
    [InlineData("erdos-renyi", "--vertices", "50", "--probability", "0.1")]
    [InlineData("erdos-renyi", "--vertices", "50", "--probability", "0.1", "--directed")]
    [InlineData("random-dag", "--vertices", "50", "--probability", "0.1")]
    [InlineData("barabasi-albert", "--vertices", "50", "--edges-per-vertex", "2")]
    [InlineData("watts-strogatz", "--vertices", "50", "--neighbors", "4", "--rewiring", "0.2")]
    public async Task Generate_with_the_same_seed_prints_the_same_graph(string family, params string[] options)
    {
        var first = new RecordingConsole();
        var second = new RecordingConsole();

        var firstExitCode = await GraphCli.RunAsync(["generate", family, .. options, "--seed", "7"], first, new FakeProcessRunner());
        var secondExitCode = await GraphCli.RunAsync(["generate", family, .. options, "--seed", "7"], second, new FakeProcessRunner());

        Assert.Equal(0, firstExitCode);
        Assert.Equal(0, secondExitCode);
        Assert.Equal(first.OutputText, second.OutputText);
        Assert.Contains("--", first.OutputText.Replace("->", "--", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_seeded_output_matches_the_library()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["generate", "erdos-renyi", "--vertices", "6", "--probability", "0.4", "--seed", "1"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        var edges = GraphGenerators.ErdosRenyi(6, 0.4, seed: 1).Edges;
        Assert.All(edges, edge => Assert.Contains($"\"{edge.Source}\" -- \"{edge.Target}\";", console.OutputText, StringComparison.Ordinal));
        Assert.Equal(edges.Count, console.OutputText.Split('\n').Count(line => line.Contains(" -- ", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("path", "--vertices", "4", "--directed")]
    [InlineData("cycle", "--vertices", "4", "--directed")]
    [InlineData("random-dag", "--vertices", "10", "--probability", "0.5", "--seed", "3")]
    public async Task Generate_directed_families_write_a_digraph(string family, params string[] options)
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["generate", family, .. options], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.StartsWith("digraph \"G\" {", console.OutputText, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--vertices", "cycle", "--vertices", "2")]
    [InlineData("--branching", "balanced-tree", "--branching", "0", "--height", "3")]
    [InlineData("--probability", "erdos-renyi", "--vertices", "5", "--probability", "1.5")]
    [InlineData("--vertices", "barabasi-albert", "--vertices", "3", "--edges-per-vertex", "3")]
    [InlineData("--neighbors", "watts-strogatz", "--vertices", "10", "--neighbors", "3", "--rewiring", "0.1")]
    public async Task Generate_with_an_invalid_value_is_a_usage_error_naming_the_option(string option, string family, params string[] options)
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["generate", family, .. options], console, new FakeProcessRunner());

        Assert.Equal(1, exitCode);
        Assert.Empty(console.OutputLines);
        Assert.Contains(option, console.ErrorText, StringComparison.Ordinal);
    }

    private static async Task<JsonElement> InspectAsync(string path)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(["inspect", "--input", path, "--json"], console, new FakeProcessRunner());
        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        return document.RootElement.Clone();
    }
}
