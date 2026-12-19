using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    [Fact]
    public async Task Run_bipartite_prints_the_two_sides_of_an_even_cycle()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("square.dot", "graph { a -- b; b -- c; c -- d; d -- a; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "bipartite", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Equal(["inputDirected: false", "isBipartite: true", "left: a, c", "right: b, d"], console.OutputLines);
    }

    [Fact]
    public async Task Run_bipartite_prints_an_odd_cycle_and_its_verification()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("triangle.dot", "graph { a -- b; b -- c; c -- a; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "bipartite", "--input", inputPath, "--verify"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("isBipartite: false", console.OutputLines);
        Assert.Contains(console.OutputLines, line => line.StartsWith("oddCycle: ", StringComparison.Ordinal) && line.Split(" -> ").Length == 3);
        Assert.Equal("verification: valid (witnessed)", console.OutputLines[^1]);
    }

    [Fact]
    public async Task Run_bipartite_as_json_has_an_odd_cycle_of_three_vertices()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite --input triangle.dot", ("triangle.dot", "graph { a -- b; b -- c; c -- a; }"));

        Assert.Equal(0, exitCode);
        Assert.Equal("run bipartite", payload.GetProperty("command").GetString());
        Assert.False(payload.GetProperty("isBipartite").GetBoolean());
        Assert.Equal(3, payload.GetProperty("oddCycle").GetArrayLength());
        Assert.Equal(0, payload.GetProperty("left").GetArrayLength());
        Assert.False(payload.TryGetProperty("verification", out _));
    }

    [Fact]
    public async Task Run_bipartite_with_verify_proves_the_sides()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run bipartite --input square.dot --verify", ("square.dot", "graph { a -- b; b -- c; c -- d; d -- a; }"));

        Assert.Equal(["a", "c"], payload.GetProperty("certificate").GetProperty("left").EnumerateArray().Select(vertex => vertex.GetString()));
        Assert.Equal("optimal", payload.GetProperty("verification").GetProperty("claim").GetString());
        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
    }
}
