using System.Text.Json.Nodes;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed class CliExactSearchTests
{
    private const string Crown = "graph { a0; b0; a1; b1; a2; b2; a0 -- b1; a0 -- b2; a1 -- b0; a1 -- b2; a2 -- b0; a2 -- b1; }";

    [Test]
    public async Task Minimum_coloring_uses_fewer_colors_than_the_greedy_one()
    {
        var greedy = await Json("run coloring", Crown);
        var result = await Json("run minimum-coloring", Crown);

        await Assert.That((int)greedy["colorCount"]!).IsEqualTo(3);
        await Assert.That((int)result["colorCount"]!).IsEqualTo(2);
        await Assert.That((int)result["lowerBound"]!).IsEqualTo(2);
        await Assert.That((bool)result["optimal"]!).IsTrue();
    }

    [Test]
    public async Task Minimum_coloring_prints_its_proof()
    {
        var (exitCode, console) = await Run(["run", "minimum-coloring", "--verify"], "graph { a -- b; b -- c; c -- a; c -- d; }");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).IsEquivalentTo(
            [
                "inputDirected: false", "optimal: true", "colorCount: 3", "lowerBound: 3", "clique: a, b, c",
                "color: a -> 0", "color: b -> 1", "color: c -> 2", "color: d -> 0", "verification: valid (optimal)",
            ],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task Minimum_coloring_of_a_self_loop_is_an_algorithm_error()
    {
        var (exitCode, console) = await Run(["run", "minimum-coloring"], "graph { a -- a; }");

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(string.Join('\n', console.ErrorLines)).Contains("self-loop");
    }

    [Test]
    public async Task Hamiltonian_cycle_follows_the_directions_of_a_directed_graph()
    {
        var found = await Json("run hamiltonian-cycle", "digraph { a -> b; b -> c; c -> a; a -> c; }");
        var none = await Json("run hamiltonian-cycle", "digraph { a -> b; b -> c; a -> c; }");

        await Assert.That((string)found["status"]!).IsEqualTo("found");
        await Assert.That(found["cycle"]!.AsArray().Select(vertex => (string)vertex!)).IsEquivalentTo(["a", "b", "c", "a"], CollectionOrdering.Matching);
        await Assert.That(found["edges"]!.AsArray().Select(edge => (int)edge!["index"]!)).IsEquivalentTo([0, 1, 2], CollectionOrdering.Matching);
        await Assert.That((string)none["status"]!).IsEqualTo("none");
    }

    [Test]
    public async Task Optimal_tour_is_shorter_than_the_heuristic_one()
    {
        // Found by search: the nearest-neighbor tour of this graph cannot be improved by 2-opt moves.
        const string Towns = """
            graph {
              a -- b [km=1]; a -- c [km=9]; a -- d [km=5]; a -- e [km=4]; b -- c [km=1]; b -- d [km=7]; b -- e [km=3];
              c -- d [km=2]; c -- e [km=8]; d -- e [km=1];
            }
            """;

        var result = await Json("run optimal-tour --weight-key km", Towns);

        await Assert.That((bool)result["optimal"]!).IsTrue();
        await Assert.That((double)result["cost"]!).IsEqualTo(9);
        await Assert.That((double)result["lowerBound"]!).IsEqualTo(9);
        await Assert.That(result["order"]!.AsArray().Count).IsEqualTo(5);
    }

    [Test]
    public async Task Optimal_tour_of_a_disconnected_graph_is_an_algorithm_error()
    {
        var (exitCode, _) = await Run(["run", "optimal-tour"], "graph { a -- b; c -- d; }");

        await Assert.That(exitCode).IsEqualTo(4);
    }

    [Test]
    public async Task A_reached_limit_is_not_an_error()
    {
        var cycle = await Json("run hamiltonian-cycle --max-steps 0", "graph { a -- b; b -- c; c -- a; }");
        var coloring = await Json("run minimum-coloring --max-steps 0", "graph { a -- b; b -- c; c -- d; d -- e; e -- a; }");
        var timed = await Json("run hamiltonian-cycle --time-limit 0", "graph { a -- b; b -- c; c -- a; }");

        await Assert.That((string)cycle["status"]!).IsEqualTo("undecided");
        await Assert.That((string)timed["status"]!).IsEqualTo("undecided");
        await Assert.That((bool)coloring["optimal"]!).IsFalse();
        await Assert.That(((int)coloring["lowerBound"]!, (int)coloring["colorCount"]!)).IsEqualTo((2, 3));
    }

    [Test]
    [Arguments("--time-limit", "-1")]
    [Arguments("--time-limit", "NaN")]
    [Arguments("--time-limit", "1e300")]
    [Arguments("--max-steps", "-1")]
    public async Task A_bad_limit_is_a_usage_error(string option, string value)
    {
        var (exitCode, console) = await Run(["run", "optimal-tour", option, value], "graph { a -- b; }");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(string.Join('\n', console.ErrorLines)).Contains(option);
    }

    [Test]
    public async Task Verify_checks_a_saved_minimum_coloring_and_rejects_a_false_clique()
    {
        using var temp = new TempDirectory();
        const string Triangle = "graph { a -- b; b -- c; c -- a; c -- d; }";
        var graph = temp.WriteFile("graph.dot", Triangle);
        var payload = await Json("run minimum-coloring --verify", Triangle);
        var saved = temp.WriteFile("saved.json", payload.ToJsonString());
        payload["certificate"]!["clique"] = new JsonArray("a", "b", "d");
        var tampered = temp.WriteFile("tampered.json", payload.ToJsonString());

        var good = new RecordingConsole();
        await Assert.That(await GraphCli.RunAsync(["verify", "--input", graph, "--payload", saved, "--json"], good, new FakeProcessRunner())).IsEqualTo(0);
        await Assert.That((string)JsonNode.Parse(good.OutputText)!["verification"]!["claim"]!).IsEqualTo("optimal");

        var bad = new RecordingConsole();
        await GraphCli.RunAsync(["verify", "--input", graph, "--payload", tampered, "--json"], bad, new FakeProcessRunner());
        await Assert.That((bool)JsonNode.Parse(bad.OutputText)!["verification"]!["valid"]!).IsFalse();
    }

    [Test]
    [Arguments("fewest-colors", "minimum-coloring")]
    [Arguments("hamiltonian-cycle", "hamiltonian-cycle")]
    [Arguments("shortest-tour", "optimal-tour")]
    public async Task Solve_answers_the_question_with_the_exact_command(string question, string command)
    {
        var result = await Json($"solve {question}", "graph { a -- b; b -- c; c -- a; }");

        await Assert.That((string)result["choice"]!["runCommand"]!).Contains($"graph run {command} --input");
        await Assert.That(result["result"]).IsNotNull();
    }

    private static async Task<JsonObject> Json(string commandLine, string graph)
    {
        var (exitCode, console) = await Run([.. commandLine.Split(' '), "--json"], graph);
        await Assert.That(exitCode).IsEqualTo(0).Because(string.Join('\n', console.ErrorLines) + console.OutputText);
        return JsonNode.Parse(console.OutputText)!.AsObject();
    }

    private static async Task<(int ExitCode, RecordingConsole Console)> Run(string[] args, string graph)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("graph.dot", graph);
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync([.. args, "--input", input], console, new FakeProcessRunner(), browser: new RecordingBrowser());
        return (exitCode, console);
    }
}
