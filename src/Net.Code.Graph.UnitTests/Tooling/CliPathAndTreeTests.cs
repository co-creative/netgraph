using System.Text.Json.Nodes;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed class CliPathAndTreeTests
{
    [Test]
    public async Task Trail_cover_prints_the_fewest_walks()
    {
        var (exitCode, console) = await Run("run trail-cover", "graph { hub -- a; hub -- b; hub -- c; }");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines[1]).IsEqualTo("trailCount: 2");
        await Assert.That(console.OutputLines.Count(line => line.StartsWith("trail: ", StringComparison.Ordinal))).IsEqualTo(2);
    }

    [Test]
    public async Task Trail_cover_follows_the_arrows_of_a_directed_graph()
    {
        var result = await Json("run trail-cover", "digraph { a -> b; c -> b; }");

        await Assert.That(result["trails"]!.AsArray().Count).IsEqualTo(2);
        await Assert.That((bool)result["trails"]![0]!["isCircuit"]!).IsFalse();
    }

    [Test]
    public async Task Merge_paths_hides_the_unmarked_vertices()
    {
        const string Graph = "digraph { a [keep=true]; d [keep=1]; b [keep=false]; a -> b; b -> c; c -> d; a -> d; }";

        var (exitCode, console) = await Run("run merge-paths --keep-key keep", Graph);
        var result = await Json("run merge-paths --keep-key keep", Graph);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).IsEquivalentTo(
            ["inputDirected: true", "vertices: a, d", "edgeCount: 2", "path: a -> b -> c -> d", "path: a -> d"], CollectionOrdering.Matching);
        await Assert.That(result["edges"]![0]!["path"]!.AsArray().Select(edge => (int)edge!["index"]!)).IsEquivalentTo([0, 1, 2], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Merge_paths_rejects_a_mark_that_is_not_a_boolean()
    {
        var (exitCode, console) = await Run("run merge-paths --keep-key keep", "digraph { a [keep=maybe]; }");

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(string.Join('\n', console.ErrorLines)).Contains("maybe");
    }

    [Test]
    public async Task Random_tree_repeats_with_a_seed_and_uses_the_weights()
    {
        const string Graph = "graph { a -- b [w=1]; b -- c [w=1]; c -- a [w=0]; }";

        var first = await Json("run random-tree --seed 5", Graph);
        var second = await Json("run random-tree --seed 5", Graph);
        var weighted = await Json("run random-tree --weight-key w", Graph);

        await Assert.That(first.ToJsonString()).IsEqualTo(second.ToJsonString());
        await Assert.That((bool)first["isSpanningTree"]!).IsTrue();
        await Assert.That(weighted["edges"]!.AsArray().Select(edge => (int)edge!["index"]!).Order()).IsEquivalentTo([0, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Random_walk_takes_its_rules_from_the_options()
    {
        const string Graph = "graph { a -- b; a -- c; }";

        var roundRobin = await Json("run random-walk --start a --steps 4 --round-robin", Graph);
        var vanishing = await Json("run random-walk --start a --steps 9 --vanishing-factor 0", Graph);

        await Assert.That(roundRobin["vertices"]!.AsArray().Select(vertex => (string)vertex!)).IsEquivalentTo(["a", "b", "a", "c", "a"], CollectionOrdering.Matching);
        await Assert.That((int)vanishing["steps"]!).IsEqualTo(1);
    }

    [Test]
    [Arguments("--round-robin --seed 1")]
    [Arguments("--round-robin --weight-key w")]
    [Arguments("--round-robin --vanishing-factor 0.5")]
    [Arguments("--vanishing-factor 1.5")]
    [Arguments("--vanishing-factor NaN")]
    public async Task Contradicting_walk_options_are_usage_errors(string options)
    {
        var (exitCode, _) = await Run($"run random-walk --start a {options}", "graph { a -- b; }");

        await Assert.That(exitCode).IsEqualTo(1);
    }

    private static async Task<JsonObject> Json(string commandLine, string graph)
    {
        var (exitCode, console) = await Run(commandLine + " --json", graph);
        await Assert.That(exitCode).IsEqualTo(0).Because(string.Join('\n', console.ErrorLines) + console.OutputText);
        return JsonNode.Parse(console.OutputText)!.AsObject();
    }

    private static async Task<(int ExitCode, RecordingConsole Console)> Run(string commandLine, string graph)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("graph.dot", graph);
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync([.. commandLine.Split(' '), "--input", input], console, new FakeProcessRunner(), browser: new RecordingBrowser());
        return (exitCode, console);
    }
}
