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

    [Test]
    public async Task Run_k_shortest_paths_lists_paths_cheapest_first_as_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "C", "--target", "H", "--k", "3", "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("k").GetInt32()).IsEqualTo(3);
        var paths = document.RootElement.GetProperty("paths").EnumerateArray().ToArray();
        await Assert.That(paths.Select(path => path.GetProperty("distance").GetDouble())).IsEquivalentTo([5d, 7d, 8d], CollectionOrdering.Matching);
        await Assert.That(paths.Select(path => string.Join(" ", path.GetProperty("path").EnumerateArray().Select(vertex => vertex.GetString())))).IsEquivalentTo(["C E F H", "C E G H", "C D F H"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_k_shortest_paths_prints_one_line_per_path()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "C", "--target", "H", "--k", "2"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("paths: 2");
        await Assert.That(console.OutputText).Contains("1. 5: C -> E -> F -> H");
        await Assert.That(console.OutputText).Contains("2. 7: C -> E -> G -> H");
    }

    [Test]
    public async Task Run_k_shortest_paths_supports_undirected_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", UndirectedWeightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "C", "--target", "A", "--k", "5", "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var first = document.RootElement.GetProperty("paths")[0];
        await Assert.That(first.GetProperty("distance").GetDouble()).IsEqualTo(5d);
        await Assert.That(first.GetProperty("path").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["C", "B", "A"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_k_shortest_paths_with_an_unreachable_target_lists_no_paths()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "H", "--target", "C", "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("paths").GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    [Arguments("0", 1)]
    [Arguments("-2", 1)]
    public async Task Run_k_shortest_paths_rejects_a_k_that_is_not_positive(string k, int expectedExitCode)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "C", "--target", "H", "--k", k],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(expectedExitCode);
    }

    [Test]
    public async Task Run_k_shortest_paths_reports_a_missing_vertex_as_an_algorithm_error()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "k-shortest-paths", "--input", inputPath, "--source", "X", "--target", "H"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(console.ErrorText).Contains("Source vertex 'X' was not found.");
    }

    [Test]
    public async Task Run_shortest_path_supports_the_bidirectional_algorithm()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("yen.dot", YenExampleDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "shortest-path", "--input", inputPath, "--source", "C", "--target", "H", "--algorithm", "bidirectional", "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("algorithm").GetString()).IsEqualTo("bidirectional");
        await Assert.That(document.RootElement.GetProperty("distance").GetDouble()).IsEqualTo(5d);
        await Assert.That(document.RootElement.GetProperty("path").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["C", "E", "F", "H"], CollectionOrdering.Matching);
    }
}
