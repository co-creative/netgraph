using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    [Test]
    public async Task Run_bipartite_prints_the_two_sides_of_an_even_cycle()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("square.dot", "graph { a -- b; b -- c; c -- d; d -- a; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "bipartite", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).IsEquivalentTo(["inputDirected: false", "isBipartite: true", "left: a, c", "right: b, d"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_bipartite_prints_an_odd_cycle_and_its_verification()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("triangle.dot", "graph { a -- b; b -- c; c -- a; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "bipartite", "--input", inputPath, "--verify"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).Contains("isBipartite: false");
        await Assert.That(console.OutputLines).Contains(line => line.StartsWith("oddCycle: ", StringComparison.Ordinal) && line.Split(" -> ").Length == 3);
        await Assert.That(console.OutputLines[^1]).IsEqualTo("verification: valid (witnessed)");
    }

    [Test]
    public async Task Run_bipartite_as_json_has_an_odd_cycle_of_three_vertices()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite --input triangle.dot", ("triangle.dot", "graph { a -- b; b -- c; c -- a; }"));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("command").GetString()).IsEqualTo("run bipartite");
        await Assert.That(payload.GetProperty("isBipartite").GetBoolean()).IsFalse();
        await Assert.That(payload.GetProperty("oddCycle").GetArrayLength()).IsEqualTo(3);
        await Assert.That(payload.GetProperty("left").GetArrayLength()).IsEqualTo(0);
        await Assert.That(payload.TryGetProperty("verification", out _)).IsFalse();
    }

    [Test]
    public async Task Run_bipartite_with_verify_proves_the_sides()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run bipartite --input square.dot --verify", ("square.dot", "graph { a -- b; b -- c; c -- d; d -- a; }"));

        await Assert.That(payload.GetProperty("certificate").GetProperty("left").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["a", "c"], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("verification").GetProperty("claim").GetString()).IsEqualTo("optimal");
        await Assert.That(payload.GetProperty("verification").GetProperty("valid").GetBoolean()).IsTrue();
    }
}
