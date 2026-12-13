using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    [Fact]
    public async Task Run_tour_visits_every_vertex_and_returns()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("towns.dot", "graph { a -- b [km=1]; b -- c [km=1]; c -- d [km=1]; d -- a [km=1]; a -- c [km=5]; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "tour", "--input", inputPath, "--start", "b", "--weight-key", "km", "--json"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(4, document.RootElement.GetProperty("cost").GetDouble());
        Assert.Equal("b", document.RootElement.GetProperty("order")[0].GetString());
        Assert.Equal(5, document.RootElement.GetProperty("walk").GetArrayLength());
    }

    [Fact]
    public async Task Run_tour_on_a_disconnected_graph_is_an_algorithm_error()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("split.dot", "graph { a -- b; c -- d; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "tour", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(4, exitCode);
    }

    [Fact]
    public async Task Run_bisection_separates_two_groups()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("groups.dot", "graph { a -- b; b -- c; c -- a; d -- e; e -- f; f -- d; c -- d; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "bisection", "--input", inputPath, "--seed", "1"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("cutWeight: 1", console.OutputText, StringComparison.Ordinal);
    }
}
