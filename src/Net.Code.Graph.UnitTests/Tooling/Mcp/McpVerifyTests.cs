using System.Text.Json.Nodes;
using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>
/// <c>verify</c> (the tool and <c>graph verify</c>) rebuilds the result from a payload's certificate and checks it with
/// the library's checkers: genuine payloads pass, altered ones fail, whatever their own <c>verification</c> says.
/// </summary>
public sealed class McpVerifyTests : IDisposable
{
    private const string Weighted = "digraph { a -> b [weight=1]; b -> c [weight=2]; a -> c [weight=5]; c -> d [weight=1] }";
    private const string UndirectedWeighted = "graph { a -- b [weight=1]; b -- c [weight=2]; a -- c [weight=5]; c -- d [weight=1] }";
    private const string NegativeCycle = "digraph { s -> a [weight=1]; a -> b [weight=-2]; b -> a [weight=1] }";
    private const string Network = "digraph { s -> a [capacity=3]; s -> b [capacity=2]; a -> t [capacity=2]; b -> t [capacity=3]; a -> b [capacity=1] }";

    private readonly TempDirectory _root = new();
    private readonly GraphMcpTools _tools;

    public McpVerifyTests() => _tools = McpTestSupport.Tools(_root.Path);

    public void Dispose() => _root.Dispose();

    public static IEnumerable<(string, string)> GenuinePayloads() =>
    [
        ( Weighted, "run shortest-path --source a --target d" ),
        ( UndirectedWeighted, "run shortest-path --source d --target a" ),
        ( Weighted, "run shortest-path --source a --target d --algorithm bellman-ford" ),
        ( NegativeCycle, "run shortest-path --source s --target b --algorithm bellman-ford" ),
        ( Weighted, "run shortest-path --source a --target d --algorithm astar" ),
        ( Weighted, "run shortest-path --source d --target a --algorithm bidirectional" ),
        ( "digraph { a -> b; b -> c; a -> c }", "run topological-sort" ),
        ( "digraph { a -> b; b -> c; c -> a }", "run topological-sort" ),
        ( "digraph { a -> b; b -> a; c -> d }", "run components --kind strong" ),
        ( "digraph { a -> b; b -> a; c -> d }", "run components --kind weak" ),
        ( "graph { a -- b; b -- c; c -- d }", "run maximal-matching" ),
        ( "graph { a -- x; a -- y; b -- x }", "run bipartite-matching" ),
        ( "graph { a -- b; b -- c; c -- a; c -- d }", "run coloring" ),
        ( "graph { a -- b; b -- c; c -- d; d -- a }", "run bipartite" ),
        ( "graph { a -- b; b -- c; c -- a }", "run bipartite" ),
        ( UndirectedWeighted, "run spanning-tree" ),
        ( UndirectedWeighted, "run spanning-tree --algorithm prim" ),
        ( Network, "run max-flow --source s --target t" ),
        ( Weighted, "run all-pairs" ),
        ( UndirectedWeighted, "run all-pairs --algorithm johnson" ),
        ( NegativeCycle, "run all-pairs" ),
    ];

    [Test]
    [MethodDataSource(nameof(GenuinePayloads))]
    public async Task A_genuine_payload_is_valid(string graph, string command)
    {
        var payload = await RunAsync(graph, command);

        var verification = await VerifyAsync(graph, payload);

        await Assert.That(verification["valid"]!.GetValue<bool>()).IsTrue();
        await Assert.That(verification["claim"]!.GetValue<string>()).IsEqualTo(payload["verification"]!["claim"]!.GetValue<string>());
    }

    [Test]
    public async Task Altered_distances_fail_and_the_violations_name_the_edge_whose_constraint_fails()
    {
        var payload = await RunAsync(Weighted, "run shortest-path --source a --target d");
        payload["certificate"]!["distances"]!["c"] = 2;

        var verification = await VerifyAsync(Weighted, payload);

        await Assert.That(verification["valid"]!.GetValue<bool>()).IsFalse();
        await Assert.That(verification["violations"]!.AsArray().SelectMany(violation => violation!["edges"]!.AsArray())).Contains(edge => edge!["source"]!.GetValue<string>() == "b" && edge["target"]!.GetValue<string>() == "c");
    }

    [Test]
    public async Task A_reported_distance_that_its_certificate_does_not_prove_fails()
    {
        var payload = await RunAsync(Weighted, "run shortest-path --source a --target d");
        payload["distance"] = 1;

        var verification = await VerifyAsync(Weighted, payload);

        await Assert.That(verification["valid"]!.GetValue<bool>()).IsFalse();
        await Assert.That(verification["violations"]!.AsArray()).Contains(violation => violation!["kind"]!.GetValue<string>() == "path-cost");
    }

    [Test]
    public async Task The_payloads_own_verification_is_ignored()
    {
        var payload = await RunAsync("digraph { a -> b; b -> c }", "run topological-sort");
        payload["certificate"]!["order"] = new JsonArray("c", "b", "a");
        payload["verification"]!["valid"] = true;

        var verification = await VerifyAsync("digraph { a -> b; b -> c }", payload);

        await Assert.That(verification["valid"]!.GetValue<bool>()).IsFalse();
        await Assert.That(verification["violations"]!.AsArray()).Contains(violation => violation!["kind"]!.GetValue<string>() == "backward-edge");
    }

    [Test]
    [Arguments("graph { a -- b; b -- c; c -- a }", "run coloring", "certificate.colors.b", "0", "coloring")]
    [Arguments("graph { a -- b; b -- c; c -- d }", "run maximal-matching", "certificate.matching.0.index", "7", "missing-edge")]
    [Arguments(Network, "run max-flow --source s --target t", "maxFlow", "4", "value")]
    [Arguments(Weighted, "run all-pairs", "distances.0.3", "1", "parent-not-tight")]
    public async Task An_altered_payload_fails_with_the_violation_of_its_checker(string graph, string command, string path, string value, string kind)
    {
        var payload = await RunAsync(graph, command);
        Set(payload, path, JsonNode.Parse(value)!);

        var verification = await VerifyAsync(graph, payload);

        await Assert.That(verification["valid"]!.GetValue<bool>()).IsFalse();
        await Assert.That(verification["violations"]!.AsArray()).Contains(violation => violation!["kind"]!.GetValue<string>() == kind);
    }

    [Test]
    public async Task A_spanning_tree_that_is_not_minimal_fails()
    {
        var payload = await RunAsync(UndirectedWeighted, "run spanning-tree");
        payload["certificate"]!["forest"] = new JsonArray(
            new JsonObject { ["source"] = "a", ["target"] = "c", ["index"] = 2 },
            new JsonObject { ["source"] = "a", ["target"] = "b", ["index"] = 0 },
            new JsonObject { ["source"] = "c", ["target"] = "d", ["index"] = 3 });

        var verification = await VerifyAsync(UndirectedWeighted, payload);

        await Assert.That(verification["valid"]!.GetValue<bool>()).IsFalse();
    }

    [Test]
    public async Task A_payload_without_a_checker_is_an_input_error_that_lists_the_commands_that_have_one()
    {
        var payload = await RunAsync(Weighted, "run pagerank", verify: false);

        var error = await VerifyErrorAsync(Weighted, payload);

        await Assert.That(error["code"]!.GetValue<string>()).IsEqualTo("usage-error");
        await Assert.That(error["hint"]!.GetValue<string>()).IsEqualTo("'verify' checks payloads of: run all-pairs, run bipartite, run bipartite-matching, run coloring, run components, run max-flow, run maximal-matching, run minimum-coloring, run shortest-path, run spanning-tree, run topological-sort.");
    }

    [Test]
    public async Task A_payload_without_a_certificate_names_the_option_that_adds_one()
    {
        var payload = await RunAsync(Weighted, "run shortest-path --source a --target d");
        payload.Remove("certificate");

        var error = await VerifyErrorAsync(Weighted, payload);

        await Assert.That(error["message"]!.GetValue<string>()).IsEqualTo("The 'run shortest-path' payload has no 'certificate'.");
    }

    [Test]
    public async Task A_solve_result_points_to_its_run_command()
    {
        var (_, payload) = await McpTestSupport.CliAsync("digraph { a -> b }", "solve", "order", "--input", "-", "--json");

        var error = await VerifyErrorAsync("digraph { a -> b }", payload);

        await Assert.That(error["hint"]!.GetValue<string>()).Contains("choice.runCommand");
    }

    [Test]
    public async Task Graph_verify_reads_the_payload_from_a_file_and_writes_text()
    {
        var payload = await RunAsync(Weighted, "run shortest-path --source a --target d");
        var graph = _root.WriteFile("g.dot", Weighted);
        var file = _root.WriteFile("result.json", payload.ToJsonString());
        var console = new RecordingConsole();

        var exitCode = await Net.Code.Graph.Tool.GraphCli.RunAsync(["verify", "--input", graph, "--payload", file], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).IsEquivalentTo(["verifiedCommand: run shortest-path", "verification: valid (optimal)"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Graph_verify_refuses_standard_input_for_both_the_graph_and_the_payload()
    {
        var (exitCode, payload) = await McpTestSupport.CliAsync("{}", "verify", "--input", "-", "--payload", "-", "--json");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(payload["error"]!["message"]!.GetValue<string>()).Contains("Only one of");
    }

    private static async Task<JsonObject> RunAsync(string graph, string command, bool verify = true)
    {
        var (exitCode, payload) = await McpTestSupport.CliAsync(graph, [.. command.Split(' '), "--input", "-", .. verify ? ["--verify"] : Array.Empty<string>(), "--json"]);
        await Assert.That(exitCode).IsEqualTo(0);
        return payload;
    }

    private async Task<JsonObject> VerifyAsync(string graph, JsonObject payload)
    {
        var result = await _tools.CallAsync("verify", new JsonObject { ["graph"] = graph, ["payload"] = payload.DeepClone() }.ToJsonString());
        await Assert.That(result.IsError).IsNotEqualTo(true);
        return result.Payload()["verification"]!.AsObject();
    }

    private async Task<JsonNode> VerifyErrorAsync(string graph, JsonObject payload)
    {
        var result = await _tools.CallAsync("verify", new JsonObject { ["graph"] = graph, ["payload"] = payload.DeepClone() }.ToJsonString());
        await Assert.That(result.IsError).IsTrue();
        return result.Payload()["error"]!;
    }

    /// <summary>Sets the value at a dotted path such as <c>certificate.matching.0.index</c>.</summary>
    private static void Set(JsonNode node, string path, JsonNode value)
    {
        var parts = path.Split('.');
        var parent = parts[..^1].Aggregate(node, (current, part) => int.TryParse(part, out var index) ? current[index]! : current[part]!);
        if (int.TryParse(parts[^1], out var last))
        {
            parent[last] = value;
        }
        else
        {
            parent[parts[^1]] = value;
        }
    }
}
