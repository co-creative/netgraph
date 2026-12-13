using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    private const string YenExampleDot = """
        digraph {
          C -> D [weight=3]; C -> E [weight=2]; D -> F [weight=4];
          E -> D [weight=1]; E -> F [weight=2]; E -> G [weight=3];
          F -> G [weight=2]; F -> H [weight=1]; G -> H [weight=2];
        }
        """;

    [Fact]
    public async Task Run_k_shortest_paths_lists_paths_cheapest_first_as_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "C", "--target", "H", "--k", "3", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(3, document.RootElement.GetProperty("k").GetInt32());
        var paths = document.RootElement.GetProperty("paths").EnumerateArray().ToArray();
        Assert.Equal([5d, 7d, 8d], paths.Select(path => path.GetProperty("distance").GetDouble()));
        Assert.Equal(
            ["C E F H", "C E G H", "C D F H"],
            paths.Select(path => string.Join(" ", path.GetProperty("path").EnumerateArray().Select(vertex => vertex.GetString()))));
    }

    [Fact]
    public async Task Run_k_shortest_paths_prints_one_line_per_path()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "C", "--target", "H", "--k", "2"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("paths: 2", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("1. 5: C -> E -> F -> H", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("2. 7: C -> E -> G -> H", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_k_shortest_paths_supports_undirected_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", UndirectedWeightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "C", "--target", "A", "--k", "5", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var first = document.RootElement.GetProperty("paths")[0];
        Assert.Equal(5d, first.GetProperty("distance").GetDouble());
        Assert.Equal(["C", "B", "A"], first.GetProperty("path").EnumerateArray().Select(vertex => vertex.GetString()!));
    }

    [Fact]
    public async Task Run_k_shortest_paths_with_an_unreachable_target_lists_no_paths()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "H", "--target", "C", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, document.RootElement.GetProperty("paths").GetArrayLength());
    }

    [Theory]
    [InlineData("0", 1)]
    [InlineData("-2", 1)]
    public async Task Run_k_shortest_paths_rejects_a_k_that_is_not_positive(string k, int expectedExitCode)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "C", "--target", "H", "--k", k],
            console,
            new FakeProcessRunner());

        Assert.Equal(expectedExitCode, exitCode);
    }

    [Fact]
    public async Task Run_k_shortest_paths_reports_a_missing_vertex_as_an_algorithm_error()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "X", "--target", "H"],
            console,
            new FakeProcessRunner());

        Assert.Equal(4, exitCode);
        Assert.Contains("Source vertex 'X' was not found.", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_shortest_path_supports_the_bidirectional_algorithm()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "shortest-path", "--input", inputPath, "--source", "C", "--target", "H", "--algorithm", "bidirectional", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal("bidirectional", document.RootElement.GetProperty("algorithm").GetString());
        Assert.Equal(5d, document.RootElement.GetProperty("distance").GetDouble());
        Assert.Equal(["C", "E", "F", "H"], document.RootElement.GetProperty("path").EnumerateArray().Select(vertex => vertex.GetString()!));
    }
}
