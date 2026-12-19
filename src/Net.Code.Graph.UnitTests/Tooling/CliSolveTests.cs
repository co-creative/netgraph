using System.CommandLine.Parsing;
using System.Text.Json.Nodes;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>graph solve</c>: facts, choice, reasons, the equivalent run command, its result and verification.</summary>
public sealed class CliSolveTests
{
    private const string Refunds = """
        digraph Refunds {
          A -> B [weight=4];
          A -> C [weight=2];
          C -> B [weight=-1];
          B -> D [weight=3];
          C -> E [weight=5];
          D -> F [weight=1];
          E -> F [weight=2];
        }
        """;

    /// <summary>A question on a graph of the documentation (or a test graph of <see cref="CliJsonSnapshotTests.Arguments"/>), with its inputs: one case per question.</summary>
    public static TheoryData<string> Questions { get; } = new()
    {
        "shortest-path --input route-map.dot --source A --target F",
        "alternative-routes --input route-map.dot --source A --target F --k 2",
        "reachability --input dependency-dag.dot --start WebApp",
        "depth-first-order --input dependency-dag.dot --start WebApp",
        "dependents --input dependency-dag.dot --start Domain",
        "order --input dependency-dag.dot",
        "cycles --input walks-and-cycles.dot",
        "condensation --input walks-and-cycles.dot",
        "transitive-reduction --input dependency-dag.dot",
        "transitive-closure --input dependency-dag.dot",
        "lowest-common-ancestor --input tree.dot --root Root --first LeftLeaf --second Right",
        "components --input social-network.dot",
        "critical-points --input cut-vertex-bridge.dot",
        "resilience --input cut-vertex-bridge.dot",
        "matching --input matching-bipartite.dot",
        "bipartite --input types-bipartite.dot",
        "coloring --input types-bipartite.dot",
        "spanning-tree --input city-routes.dot",
        "max-flow --input flow-network.dot --source Warehouse --target Store",
        "communities --input social-network.dot --seed 3",
        "rank --input social-network.dot",
        "centrality --input social-network.dot",
        "all-pairs --input route-map.dot",
        "eulerian --input walks-and-cycles.dot",
        "tour --input city-routes.dot",
        "bisection --input social-network.dot --seed 1",
        "cliques --input types-complete-k4.dot",
        "vertex-cover --input social-network.dot",
        "random-walk --input social-network.dot --start Alice --seed 7",
    };

    [Fact]
    public void Every_question_has_a_case()
    {
        var covered = ((IEnumerable<object[]>)Questions).Select(row => ((string)row[0]).Split(' ')[0]).ToHashSet(StringComparer.Ordinal);

        Assert.All(QuestionCatalog.Default.Questions, question => Assert.Contains(question.Key, covered));
    }

    [Theory]
    [MemberData(nameof(Questions))]
    public async Task The_run_command_reproduces_the_result(string commandLine)
    {
        using var temp = new TempDirectory();
        var (exitCode, payload, console) = await SolveAsync(commandLine, temp);

        Assert.True(exitCode == 0, console.ErrorText);
        Assert.Equal("solve", payload["command"]!.GetValue<string>());
        var runCommand = payload["choice"]!["runCommand"]!.GetValue<string>();
        Assert.StartsWith("graph run ", runCommand, StringComparison.Ordinal);
        Assert.True(JsonNode.DeepEquals(await RunAsync(runCommand), payload["result"]), $"'{runCommand}' gives another result.");
    }

    [Fact]
    public async Task Negative_weights_choose_Bellman_Ford()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("refunds.dot", Refunds);

        var (exitCode, payload, _) = await SolveAsync($"shortest-path --input {input} --source A --target F", temp);

        Assert.Equal(0, exitCode);
        Assert.True(payload["facts"]!["hasNegativeWeights"]!.GetValue<bool>());
        Assert.Equal("bellman-ford", payload["choice"]!["algorithm"]!.GetValue<string>());
        Assert.Contains("negative", payload["choice"]!["reasons"]![0]!.GetValue<string>(), StringComparison.Ordinal);
        var dijkstra = payload["rejected"]!.AsArray().Single(rejection => rejection!["algorithm"]!.GetValue<string>() == "dijkstra");
        Assert.StartsWith("Dijkstra requires non-negative weights", dijkstra!["reason"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal(5, payload["result"]!["distance"]!.GetValue<double>());
        Assert.True(payload["verification"]!["valid"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Dijkstra_on_the_route_map_names_the_equivalent_command_and_links()
    {
        using var temp = new TempDirectory();
        var input = Path.Combine(CliJsonSnapshotTests.SampleFolder, "route-map.dot");

        var (_, payload, _) = await SolveAsync($"shortest-path --input {input} --source A --target F", temp);

        Assert.Equal($"graph run shortest-path --input {input} --source A --target F --algorithm dijkstra", payload["choice"]!["runCommand"]!.GetValue<string>());
        Assert.Equal("optimal", payload["verification"]!["claim"]!.GetValue<string>());
        Assert.Null(payload["result"]!["certificate"]);
        Assert.Equal("https://jhgbrt.github.io/graph/playground/?sample=route-map&ask=path&from=A&to=F", payload["links"]!["playground"]!.GetValue<string>());
        Assert.Equal(
            ["https://jhgbrt.github.io/graph/graph-theory/shortest-paths.html", "https://jhgbrt.github.io/graph/SHORTEST_PATHS.html"],
            payload["links"]!["docs"]!.AsArray().Select(link => link!.GetValue<string>()));
    }

    [Fact]
    public async Task A_graph_that_is_not_a_sample_has_no_playground_link()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("route-map.dot", "digraph { A -> F [weight=1]; }");

        var (_, payload, _) = await SolveAsync($"shortest-path --input {input} --source A --target F", temp);

        Assert.Null(payload["links"]!["playground"]);
    }

    [Fact]
    public async Task A_path_with_a_space_is_quoted_in_the_run_command()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile(Path.Combine("with space", "route map.dot"), File.ReadAllText(Path.Combine(CliJsonSnapshotTests.SampleFolder, "route-map.dot")));

        var (exitCode, payload, _) = await SolveAsync(["shortest-path", "--input", input, "--source", "A", "--target", "F"]);

        var runCommand = payload["choice"]!["runCommand"]!.GetValue<string>();
        Assert.Equal(0, exitCode);
        Assert.Contains($"--input \"{input}\"", runCommand, StringComparison.Ordinal);
        Assert.True(JsonNode.DeepEquals(await RunAsync(runCommand), payload["result"]));
        Assert.NotNull(payload["links"]!["playground"]);
    }

    [Fact]
    public async Task Explain_only_stops_after_the_choice()
    {
        using var temp = new TempDirectory();

        var (exitCode, payload, _) = await SolveAsync("order --input dependency-dag.dot --explain-only", temp);

        Assert.Equal(0, exitCode);
        Assert.Equal("topological-sort", payload["choice"]!["algorithm"]!.GetValue<string>());
        Assert.True(payload["facts"]!["isAcyclic"]!.GetValue<bool>());
        Assert.Equal(JsonValueKindNull, Kind(payload, "result"));
        Assert.Equal(JsonValueKindNull, Kind(payload, "verification"));
    }

    [Fact]
    public async Task No_verify_and_commands_without_a_checker_leave_verification_null()
    {
        using var temp = new TempDirectory();

        var (_, unverified, _) = await SolveAsync("spanning-tree --input city-routes.dot --no-verify", temp);
        var (_, unverifiable, _) = await SolveAsync("rank --input social-network.dot", temp);
        var (_, verified, _) = await SolveAsync("spanning-tree --input city-routes.dot", temp);

        Assert.Equal(JsonValueKindNull, Kind(unverified, "verification"));
        Assert.Equal(JsonValueKindNull, Kind(unverifiable, "verification"));
        Assert.True(verified["verification"]!["valid"]!.GetValue<bool>());
        Assert.True(JsonNode.DeepEquals(unverified["result"], verified["result"]));
    }

    [Fact]
    public async Task The_verification_is_the_one_run_verify_reports()
    {
        using var temp = new TempDirectory();

        var (_, payload, _) = await SolveAsync("matching --input matching-bipartite.dot", temp);

        var run = await RunAsync(payload["choice"]!["runCommand"]!.GetValue<string>() + " --verify", keepVerification: true);
        Assert.True(JsonNode.DeepEquals(run["verification"], payload["verification"]));
    }

    [Fact]
    public async Task Matching_on_a_graph_with_a_triangle_is_maximal_not_maximum()
    {
        using var temp = new TempDirectory();

        var (exitCode, payload, _) = await SolveAsync("matching --input types-complete-k4.dot", temp);

        Assert.Equal(0, exitCode);
        Assert.Equal("greedy-maximal", payload["choice"]!["algorithm"]!.GetValue<string>());
        Assert.Contains(payload["choice"]!["reasons"]!.AsArray(), reason => reason!.GetValue<string>().Contains("not necessarily maximum", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_input_the_chosen_command_does_not_take_is_left_out_with_a_reason()
    {
        using var temp = new TempDirectory();

        var (exitCode, payload, _) = await SolveAsync("matching --input types-complete-k4.dot --left-key side", temp);

        Assert.Equal(0, exitCode);
        Assert.DoesNotContain("--left-key", payload["choice"]!["runCommand"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Contains(payload["choice"]!["reasons"]!.AsArray(), reason => reason!.GetValue<string>().Contains("'--left-key'", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Standard_input_is_read_once_and_named_in_the_run_command()
    {
        var console = new RecordingConsole { Input = new StringReader(File.ReadAllText(Path.Combine(CliJsonSnapshotTests.SampleFolder, "dependency-dag.dot"))) };

        var exitCode = await GraphCli.RunAsync(["solve", "order", "--input", "-", "--json"], console, new FakeProcessRunner());

        var payload = JsonNode.Parse(console.OutputText)!;
        Assert.Equal(0, exitCode);
        Assert.Equal("graph run topological-sort --input -", payload["choice"]!["runCommand"]!.GetValue<string>());
        Assert.Equal("WebApp", payload["result"]!["order"]![0]!.GetValue<string>());
        Assert.Equal("https://jhgbrt.github.io/graph/playground/?sample=dependency-dag&ask=order", payload["links"]!["playground"]!.GetValue<string>());
    }

    [Fact]
    public async Task Input_options_are_part_of_the_run_command()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.txt", "source,target,weight\nA,B,2\nB,C,1\n");

        var (exitCode, payload, _) = await SolveAsync(["shortest-path", "--input", input, "--input-format", "edge-list", "--undirected", "--source", "C", "--target", "A"]);

        var runCommand = payload["choice"]!["runCommand"]!.GetValue<string>();
        Assert.Equal(0, exitCode);
        Assert.Equal($"graph run shortest-path --input {input} --input-format edge-list --undirected --source C --target A --algorithm dijkstra", runCommand);
        Assert.Equal(3, payload["result"]!["distance"]!.GetValue<double>());
    }

    [Fact]
    public async Task Text_output_explains_the_choice_and_prints_the_run()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["solve", "shortest-path", "--input", Path.Combine(CliJsonSnapshotTests.SampleFolder, "route-map.dot"), "--source", "A", "--target", "F"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("question: shortest-path", console.OutputLines);
        Assert.Contains("facts: directed=true, vertices=6, edges=9, weighted=true, hasNegativeWeights=false, hasHeuristic=false", console.OutputLines);
        Assert.Contains("algorithm: dijkstra", console.OutputLines);
        Assert.Contains(console.OutputLines, line => line.StartsWith("reason: No edge has a negative 'weight'", StringComparison.Ordinal));
        Assert.Contains(console.OutputLines, line => line.StartsWith("rejected: bellman-ford: ", StringComparison.Ordinal));
        Assert.Contains(console.OutputLines, line => line.StartsWith("run: graph run shortest-path ", StringComparison.Ordinal));
        Assert.Contains("distance: 6", console.OutputLines);
        Assert.Contains("verification: valid (optimal)", console.OutputLines);
    }

    [Fact]
    public async Task An_unknown_question_is_a_usage_error_that_names_graph_questions()
    {
        using var temp = new TempDirectory();

        var (exitCode, payload, _) = await SolveAsync("flows --input route-map.dot", temp);

        Assert.Equal(1, exitCode);
        Assert.Equal("usage-error", payload["error"]!["code"]!.GetValue<string>());
        Assert.Contains("'graph questions'", payload["error"]!["hint"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("shortest-path --input route-map.dot --source A", "'--target'")]
    [InlineData("order --input dependency-dag.dot --source A", "'--source' is not an input")]
    public async Task Inputs_are_checked_against_the_question(string commandLine, string message)
    {
        using var temp = new TempDirectory();

        var (exitCode, payload, _) = await SolveAsync(commandLine, temp);

        Assert.Equal(1, exitCode);
        Assert.Contains(message, payload["error"]!["message"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Contains("'graph questions ", payload["error"]!["hint"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_directed_question_on_an_undirected_graph_is_an_algorithm_error()
    {
        using var temp = new TempDirectory();

        var (exitCode, payload, _) = await SolveAsync("order --input social-network.dot", temp);

        Assert.Equal(4, exitCode);
        Assert.Contains("applies to directed graphs", payload["error"]!["message"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failing_run_is_reported_as_the_error_of_solve()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("plain.dot", "digraph { A -> B; }");

        var (exitCode, payload, console) = await SolveAsync($"shortest-path --input {input} --source A --target B", temp);

        Assert.Equal(4, exitCode);
        Assert.Equal("solve", payload["command"]!.GetValue<string>());
        Assert.Equal("algorithm-error", payload["error"]!["code"]!.GetValue<string>());
        Assert.NotEmpty(console.ErrorLines);
    }

    private const System.Text.Json.JsonValueKind JsonValueKindNull = System.Text.Json.JsonValueKind.Null;

    private static System.Text.Json.JsonValueKind Kind(JsonNode payload, string field) =>
        payload.AsObject().TryGetPropertyValue(field, out var value) && value is not null ? value.GetValueKind() : JsonValueKindNull;

    private static Task<(int ExitCode, JsonNode Payload, RecordingConsole Console)> SolveAsync(string commandLine, TempDirectory temp) =>
        SolveAsync(CliJsonSnapshotTests.Arguments(commandLine, temp));

    private static async Task<(int ExitCode, JsonNode Payload, RecordingConsole Console)> SolveAsync(string[] arguments)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(["solve", .. arguments, "--json"], console, new FakeProcessRunner());
        return (exitCode, JsonNode.Parse(console.OutputText)!, console);
    }

    /// <summary>Runs a <c>graph run</c> command line as a shell would split it, and returns its payload without the two envelope fields.</summary>
    private static async Task<JsonObject> RunAsync(string commandLine, bool keepVerification = false)
    {
        var words = CommandLineParser.SplitCommandLine(commandLine).ToArray();
        Assert.Equal("graph", words[0]);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync([.. words.Skip(1), "--json"], console, new FakeProcessRunner());

        Assert.True(exitCode == 0, console.ErrorText);
        var payload = JsonNode.Parse(console.OutputText)!.AsObject();
        payload.Remove("schemaVersion");
        payload.Remove("command");
        if (!keepVerification)
        {
            Assert.Null(payload["verification"]);
        }

        return payload;
    }
}
