using System.Text.Json.Nodes;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>Every tool's result equals the payload the matching command line prints with <c>--json</c>.</summary>
public sealed class McpCliParityTests : IDisposable
{
    private const string Weighted = "digraph { a -> b [weight=1]; b -> c [weight=2]; a -> c [weight=5]; c -> d [weight=1] }";

    private readonly TempDirectory _root = new();

    public void Dispose() => _root.Dispose();

    public static IEnumerable<(string, string, string?, string)> TextCases() =>
    [
        ( "inspect", """{ "graph": "digraph { a -> b; b -> c }" }""", "digraph { a -> b; b -> c }", "inspect --input - --json" ),
        ( "solve", """{ "question": "order", "graph": "digraph { a -> b; b -> c }" }""", "digraph { a -> b; b -> c }", "solve order --input - --json" ),
        (
            "solve",
            """{ "question": "shortest-path", "graph": "WEIGHTED", "inputs": { "source": "a", "target": "d" }, "explainOnly": true }""",
            Weighted,
            "solve shortest-path --input - --source a --target d --explain-only --json"
        ),
        (
            "run",
            """{ "algorithm": "shortest-path", "graph": "WEIGHTED", "options": { "source": "a", "target": "d" }, "verify": true }""",
            Weighted,
            "run shortest-path --input - --source a --target d --verify --json"
        ),
        (
            "run",
            """{ "algorithm": "k-shortest-paths", "graph": "WEIGHTED", "options": { "source": "a", "target": "d", "k": 2 } }""",
            Weighted,
            "run k-shortest-paths --input - --source a --target d --k 2 --json"
        ),
        ( "run", """{ "algorithm": "traversal", "graph": "WEIGHTED", "options": { "start": "a", "reverse": false } }""", Weighted, "run traversal --input - --start a --json" ),
        ( "run", """{ "algorithm": "components", "graph": "WEIGHTED", "options": { "kind": "strong" } }""", Weighted, "run components --input - --kind strong --json" ),
        ( "run", """{ "algorithm": "pagerank", "graph": "WEIGHTED", "options": { "damping": 0.9 } }""", Weighted, "run pagerank --input - --damping 0.9 --json" ),
        ( "run", """{ "algorithm": "shortest-path", "graph": "WEIGHTED", "options": { "source": "a", "target": "zz" } }""", Weighted, "run shortest-path --input - --source a --target zz --json" ),
        ( "run", """{ "algorithm": "topological-sort", "graph": "a,b\nb,c\n", "format": "edge-list" }""", "a,b\nb,c\n", "run topological-sort --input - --input-format edge-list --json" ),
        ( "convert", """{ "graph": "WEIGHTED", "to": "graphml" }""", Weighted, "convert --input - --to graphml --json" ),
        ( "questions", "{}", null, "questions --json" ),
        ( "questions", """{ "question": "shortest-path" }""", null, "questions shortest-path --json" ),
        ( "generate", """{ "kind": "grid", "options": { "rows": 2, "columns": 3 } }""", null, "generate grid --rows 2 --columns 3 --json" ),
        ( "generate", """{ "kind": "path", "options": { "vertices": 4, "directed": true } }""", null, "generate path --vertices 4 --directed --json" ),
        ( "schema", """{ "command": "run shortest-path" }""", null, "schema run shortest-path --json" ),
        ( "schema", "{}", null, "schema --list --json" ),
    ];

    [Test]
    [MethodDataSource(nameof(TextCases))]
    public async Task A_tool_returns_what_the_command_line_prints(string tool, string arguments, string? standardInput, string commandLine)
    {
        var tools = McpTestSupport.Tools(_root.Path);

        var result = await tools.CallAsync(tool, arguments.Replace("WEIGHTED", Weighted.Replace("\"", "\\\"", StringComparison.Ordinal), StringComparison.Ordinal));
        var (exitCode, expected) = await McpTestSupport.CliAsync(standardInput, commandLine.Split(' '));

        await McpTestSupport.AssertSameJson(expected, result.Payload());
        await Assert.That(result.IsError).IsEqualTo(exitCode != 0);
    }

    [Test]
    public async Task Solve_with_inline_dot_chooses_topological_sort_and_orders_the_vertices()
    {
        var tools = McpTestSupport.Tools(_root.Path);

        var payload = (await tools.CallAsync("solve", """{ "question": "order", "graph": "digraph { a -> b; b -> c }" }""")).Payload();

        await Assert.That(payload["choice"]!["algorithm"]!.GetValue<string>()).IsEqualTo("topological-sort");
        await Assert.That(payload["result"]!["order"]!.AsArray().Select(vertex => vertex!.GetValue<string>())).IsEquivalentTo(["a", "b", "c"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_path_under_the_root_is_read_as_the_command_line_reads_the_file()
    {
        var file = Path.GetFullPath(_root.WriteFile("graphs/route.dot", Weighted));
        var tools = McpTestSupport.Tools(_root.Path);

        var result = await tools.CallAsync("solve", """{ "question": "shortest-path", "path": "graphs/route.dot", "inputs": { "source": "a", "target": "d" } }""");
        var (_, expected) = await McpTestSupport.CliAsync(null, "solve", "shortest-path", "--input", file, "--source", "a", "--target", "d", "--json");

        await McpTestSupport.AssertSameJson(expected, result.Payload());
    }

    [Test]
    public async Task Convert_of_a_path_writes_no_file_next_to_it()
    {
        _root.WriteFile("route.dot", Weighted);
        var tools = McpTestSupport.Tools(_root.Path);

        var payload = (await tools.CallAsync("convert", """{ "path": "route.dot", "to": "gml" }""")).Payload();

        await Assert.That(payload["outputPath"]).IsNull();
        await Assert.That(payload["text"]!.GetValue<string>()).Contains("graph [");
        await Assert.That(Directory.GetFiles(_root.Path).Select(path => Path.GetFileName(path))).IsEquivalentTo(["route.dot"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Isomorphism_takes_its_second_graph_as_a_path()
    {
        var first = _root.WriteFile("first.dot", "graph { a -- b; b -- c }");
        var second = _root.WriteFile("second.dot", "graph { x -- y; y -- z }");
        var tools = McpTestSupport.Tools(_root.Path);

        var result = await tools.CallAsync("run", """{ "algorithm": "isomorphism", "path": "first.dot", "secondPath": "second.dot", "verify": true }""");
        var (_, expected) = await McpTestSupport.CliAsync(null, "run", "isomorphism", first, second, "--verify", "--json");

        await McpTestSupport.AssertSameJson(expected, result.Payload());
    }

    [Test]
    [Arguments("""{ "algorithm": "shortest-path", "graph": "digraph { a -> b }", "options": { "source": "a", "target": "zz" } }""", "algorithm-error")]
    [Arguments("""{ "algorithm": "no-such-thing", "graph": "digraph { a -> b }" }""", "usage-error")]
    [Arguments("""{ "algorithm": "traversal", "graph": "digraph { a -> b }", "options": { "start": "a", "input": "x" } }""", "usage-error")]
    [Arguments("""{ "algorithm": "traversal", "graph": "digraph { a -> b }", "path": "g.dot", "options": { "start": "a" } }""", "usage-error")]
    [Arguments("""{ "algorithm": "traversal", "options": { "start": "a" } }""", "usage-error")]
    [Arguments("""{ "algorithm": "traversal", "graph": "digraph { a -> ", "options": { "start": "a" } }""", "graph-parse-error")]
    public async Task An_error_is_a_tool_result_with_the_error_payload_and_a_hint(string arguments, string code)
    {
        var tools = McpTestSupport.Tools(_root.Path);

        var result = await tools.CallAsync("run", arguments);

        var error = result.Payload()["error"]!;
        await Assert.That(result.IsError).IsTrue();
        await Assert.That(error["code"]!.GetValue<string>()).IsEqualTo(code);
        await Assert.That(result.Payload()["command"]!.GetValue<string>()).StartsWith("run");
        if (code == "usage-error" || code == "algorithm-error")
        {
            await Assert.That(string.IsNullOrEmpty(error["message"]!.GetValue<string>())).IsFalse();
        }
    }

    [Test]
    public async Task An_option_the_command_does_not_have_lists_the_options_it_has()
    {
        var tools = McpTestSupport.Tools(_root.Path);

        var error = (await tools.CallAsync("run", """{ "algorithm": "traversal", "graph": "digraph { a -> b }", "options": { "begin": "a" } }""")).Payload()["error"]!;

        await Assert.That(error["message"]!.GetValue<string>()).IsEqualTo("'begin' is not an option of 'run traversal'.");
        await Assert.That(error["hint"]!.GetValue<string>()).IsEqualTo("Its options: start, strategy, reverse.");
    }

    [Test]
    public async Task Verify_returns_what_graph_verify_prints()
    {
        var tools = McpTestSupport.Tools(_root.Path);
        var (_, run) = await McpTestSupport.CliAsync(Weighted, "run", "shortest-path", "--input", "-", "--source", "a", "--target", "d", "--verify", "--json");
        var payloadFile = _root.WriteFile("payload.json", run.ToJsonString());

        var result = await tools.CallAsync("verify", new JsonObject { ["graph"] = Weighted, ["payload"] = run.DeepClone() }.ToJsonString());
        var (_, expected) = await McpTestSupport.CliAsync(Weighted, "verify", "--input", "-", "--payload", payloadFile, "--json");

        await McpTestSupport.AssertSameJson(expected, result.Payload());
        await Assert.That(result.Payload()["verification"]!["valid"]!.GetValue<bool>()).IsTrue();
    }
}
