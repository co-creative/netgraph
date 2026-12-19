using System.Text.Json;
using System.Text.Json.Nodes;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>--verify</c> on the <c>run</c> commands that have a checker, and its refusal elsewhere.</summary>
public sealed class CliVerifyTests
{
    private const string RouteMap = """
        digraph {
          A [h=6]; B [h=4]; C [h=4]; D [h=2]; E [h=1]; F [h=0];
          A -> B [weight=2];
          A -> C [weight=6];
          B -> C [weight=2];
          B -> D [weight=2];
          C -> D [weight=2];
          C -> E [weight=4];
          D -> E [weight=1];
          D -> F [weight=7];
          E -> F [weight=1];
        }
        """;

    [Fact]
    public async Task Dijkstra_is_proved_optimal_with_distances_and_parent_edges()
    {
        var (exitCode, payload) = await RunJsonAsync("run shortest-path --input g.dot --source A --target F --verify", ("g.dot", RouteMap));

        Assert.Equal(0, exitCode);
        var verification = payload.GetProperty("verification");
        Assert.True(verification.GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", verification.GetProperty("claim").GetString());
        Assert.Equal(0, verification.GetProperty("violations").GetArrayLength());
        var certificate = payload.GetProperty("certificate");
        Assert.Equal("dijkstra", certificate.GetProperty("algorithm").GetString());
        Assert.Equal("A", certificate.GetProperty("source").GetString());
        Assert.Equal(6d, certificate.GetProperty("distances").GetProperty("F").GetDouble());
        Assert.False(certificate.GetProperty("parentEdges").TryGetProperty("A", out _));
        AssertEdge(certificate.GetProperty("parentEdges").GetProperty("F"), "E", "F", 8);
        Assert.Equal(0, certificate.GetProperty("negativeCycle").GetArrayLength());
    }

    [Theory]
    [InlineData("astar --heuristic-key h")]
    [InlineData("bidirectional")]
    public async Task Path_only_algorithms_are_certified_by_a_single_source_run(string algorithm)
    {
        var (exitCode, payload) = await RunJsonAsync($"run shortest-path --input g.dot --source A --target F --algorithm {algorithm} --verify", ("g.dot", RouteMap));

        Assert.Equal(0, exitCode);
        Assert.Equal("dijkstra", payload.GetProperty("certificate").GetProperty("algorithm").GetString());
        Assert.Equal(6d, payload.GetProperty("certificate").GetProperty("distances").GetProperty("F").GetDouble());
        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", payload.GetProperty("verification").GetProperty("claim").GetString());
    }

    [Fact]
    public async Task A_star_with_an_overestimating_heuristic_fails_the_path_cost_check()
    {
        const string Graph = "digraph { s [h=0]; a [h=100]; g [h=0]; s -> g [weight=10]; s -> a [weight=1]; a -> g [weight=1]; }";

        var (exitCode, payload) = await RunJsonAsync("run shortest-path --input g.dot --source s --target g --algorithm astar --heuristic-key h --verify", ("g.dot", Graph));

        Assert.Equal(0, exitCode);
        Assert.Equal(10d, payload.GetProperty("distance").GetDouble());
        var verification = payload.GetProperty("verification");
        Assert.False(verification.GetProperty("valid").GetBoolean());
        var violation = Assert.Single(verification.GetProperty("violations").EnumerateArray());
        Assert.Equal("path-cost", violation.GetProperty("kind").GetString());
        Assert.Contains("10", violation.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Equal(["g"], violation.GetProperty("vertices").EnumerateArray().Select(vertex => vertex.GetString()));
    }

    [Fact]
    public async Task Unreachable_target_agrees_with_the_certificate()
    {
        var (_, payload) = await RunJsonAsync("run shortest-path --input g.dot --source b --target a --algorithm bidirectional --verify", ("g.dot", "digraph { a -> b [weight=1]; }"));

        Assert.False(payload.GetProperty("reachable").GetBoolean());
        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
    }

    [Fact]
    public async Task A_negative_weight_beyond_the_target_fails_the_certificate_run_with_a_hint()
    {
        const string Graph = "digraph { A -> B [weight=1]; B -> C [weight=-1]; }";

        var (exitCode, payload) = await RunJsonAsync("run shortest-path --input g.dot --source A --target B --algorithm bidirectional --verify", ("g.dot", Graph));

        Assert.Equal(4, exitCode);
        Assert.Equal("algorithm-error", payload.GetProperty("error").GetProperty("code").GetString());
        Assert.Contains("bellman-ford", payload.GetProperty("error").GetProperty("hint").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Bellman_ford_witnesses_a_negative_cycle_with_its_edges()
    {
        const string Graph = "digraph { A -> B [weight=1]; B -> C [weight=1]; C -> D [weight=-3]; D -> B [weight=1]; }";

        var (_, payload) = await RunJsonAsync("run shortest-path --input g.dot --source A --target D --algorithm bellman-ford --verify", ("g.dot", Graph));

        Assert.Equal("witnessed", payload.GetProperty("verification").GetProperty("claim").GetString());
        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        var cycle = payload.GetProperty("certificate").GetProperty("negativeCycle").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()).ToArray();
        Assert.Equal(3, cycle.Length);
        Assert.Equal([1, 2, 3], cycle.Order());
    }

    [Fact]
    public async Task Edges_of_an_undirected_input_refer_to_the_file_edge_as_written()
    {
        var (_, payload) = await RunJsonAsync("run shortest-path --input g.dot --source a --target c --verify", ("g.dot", "graph { a -- b [weight=1]; c -- b [weight=1]; }"));

        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        AssertEdge(payload.GetProperty("certificate").GetProperty("parentEdges").GetProperty("c"), "c", "b", 1);
    }

    [Fact]
    public async Task Parallel_edges_keep_their_own_reference()
    {
        var (_, payload) = await RunJsonAsync("run shortest-path --input g.dot --source a --target b --verify", ("g.dot", "digraph { a -> b [weight=5]; a -> b [weight=1]; }"));

        AssertEdge(payload.GetProperty("certificate").GetProperty("parentEdges").GetProperty("b"), "a", "b", 1);
    }

    [Fact]
    public async Task Topological_order_is_proved_and_a_cycle_is_witnessed()
    {
        var (_, acyclic) = await RunJsonAsync("run topological-sort --input g.dot --verify", ("g.dot", "digraph { a -> b; b -> c; }"));
        var (_, cyclic) = await RunJsonAsync("run topological-sort --input g.dot --verify", ("g.dot", "digraph { a -> b; b -> c; c -> a; c -> d; }"));

        Assert.Equal("optimal", acyclic.GetProperty("verification").GetProperty("claim").GetString());
        Assert.Equal(["a", "b", "c"], acyclic.GetProperty("certificate").GetProperty("order").EnumerateArray().Select(vertex => vertex.GetString()));
        Assert.Equal(0, acyclic.GetProperty("certificate").GetProperty("cycle").GetArrayLength());
        Assert.True(cyclic.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("witnessed", cyclic.GetProperty("verification").GetProperty("claim").GetString());
        Assert.Equal(3, cyclic.GetProperty("certificate").GetProperty("cycle").GetArrayLength());
    }

    [Theory]
    [InlineData("weak")]
    [InlineData("strong")]
    public async Task Components_are_proved_with_the_component_of_each_vertex(string kind)
    {
        var (_, payload) = await RunJsonAsync($"run components --input g.dot --kind {kind} --verify", ("g.dot", "digraph { a -> b; b -> a; b -> c; d; }"));

        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", payload.GetProperty("verification").GetProperty("claim").GetString());
        var componentOf = payload.GetProperty("certificate").GetProperty("componentOf");
        var components = payload.GetProperty("components");
        foreach (var vertex in new[] { "a", "b", "c", "d" })
        {
            var index = componentOf.GetProperty(vertex).GetInt32();
            Assert.Contains(vertex, components[index].EnumerateArray().Select(member => member.GetString()));
        }
    }

    [Fact]
    public async Task Greedy_matching_is_only_feasible()
    {
        var (_, payload) = await RunJsonAsync("run maximal-matching --input g.dot --verify", ("g.dot", "digraph { a -> b; b -> c; c -> d; }"));

        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("feasible", payload.GetProperty("verification").GetProperty("claim").GetString());
        var matching = payload.GetProperty("certificate").GetProperty("matching").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()).ToArray();
        Assert.NotEmpty(matching);
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("certificate").GetProperty("vertexCover").ValueKind);
    }

    [Fact]
    public async Task Greedy_coloring_is_only_feasible()
    {
        var (_, payload) = await RunJsonAsync("run coloring --input g.dot --verify", ("g.dot", "graph { a -- b; b -- c; c -- a; }"));

        Assert.Equal("feasible", payload.GetProperty("verification").GetProperty("claim").GetString());
        Assert.Equal(3, payload.GetProperty("certificate").GetProperty("colors").EnumerateObject().Count());
    }

    [Fact]
    public async Task Isomorphism_is_witnessed_and_not_isomorphic_is_unverifiable()
    {
        var (exitCode, same) = await RunJsonAsync("run isomorphism first.dot second.dot --verify", ("first.dot", "graph { a -- b; b -- c; }"), ("second.dot", "graph { x -- y; y -- z; }"));
        var (otherExitCode, different) = await RunJsonAsync("run isomorphism first.dot second.dot --verify", ("first.dot", "graph { a -- b; b -- c; }"), ("second.dot", "graph { x -- y; y -- z; z -- x; }"));

        Assert.Equal(0, exitCode);
        Assert.Equal("witnessed", same.GetProperty("verification").GetProperty("claim").GetString());
        Assert.Equal("y", same.GetProperty("certificate").GetProperty("mapping").GetProperty("b").GetString());
        Assert.Equal(0, otherExitCode);
        Assert.False(different.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("unverifiable", different.GetProperty("verification").GetProperty("claim").GetString());
        Assert.Equal("no-certificate", different.GetProperty("verification").GetProperty("violations")[0].GetProperty("kind").GetString());
    }

    [Fact]
    public async Task Max_flow_is_proved_optimal_with_the_flow_on_every_edge()
    {
        const string Network = "digraph { s -> a [capacity=3]; s -> b [capacity=2]; a -> t [capacity=2]; b -> t [capacity=3]; a -> b [capacity=1]; }";

        var (exitCode, payload) = await RunJsonAsync("run max-flow --input g.dot --source s --target t --verify", ("g.dot", Network));

        Assert.Equal(0, exitCode);
        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", payload.GetProperty("verification").GetProperty("claim").GetString());
        var flows = payload.GetProperty("certificate").GetProperty("flows").EnumerateArray().ToArray();
        Assert.Equal([0, 1, 2, 3, 4], flows.Select(flow => flow.GetProperty("edge").GetProperty("index").GetInt32()));
        Assert.Contains("s", payload.GetProperty("certificate").GetProperty("sourceSide").EnumerateArray().Select(vertex => vertex.GetString()));
    }

    [Fact]
    public async Task Spanning_forest_of_a_disconnected_graph_is_proved_optimal()
    {
        var (_, payload) = await RunJsonAsync("run spanning-tree --input g.dot --algorithm prim --verify", ("g.dot", "graph { a -- b [weight=2]; b -- c [weight=1]; a -- c [weight=3]; x -- y [weight=4]; }"));

        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", payload.GetProperty("verification").GetProperty("claim").GetString());
        Assert.Equal([0, 1, 3], payload.GetProperty("certificate").GetProperty("forest").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()).Order());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" --left-key left")]
    public async Task Bipartite_matching_is_proved_maximum_by_its_cover(string sides)
    {
        const string Graph = "graph { a [left=1]; b [left=1]; x; y; a -- x; a -- y; b -- x; }";

        var (exitCode, payload) = await RunJsonAsync($"run bipartite-matching --input g.dot{sides} --verify", ("g.dot", Graph));

        Assert.Equal(0, exitCode);
        Assert.Equal("optimal", payload.GetProperty("verification").GetProperty("claim").GetString());
        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        var certificate = payload.GetProperty("certificate");
        Assert.Equal(2, certificate.GetProperty("matching").GetArrayLength());
        Assert.Equal(2, certificate.GetProperty("vertexCover").GetArrayLength());
    }

    [Theory]
    [InlineData("floyd-warshall")]
    [InlineData("johnson")]
    public async Task All_pairs_distances_are_proved_optimal_with_a_matrix_of_first_edges(string algorithm)
    {
        var (_, payload) = await RunJsonAsync($"run all-pairs --input g.dot --algorithm {algorithm} --verify", ("g.dot", RouteMap));

        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", payload.GetProperty("verification").GetProperty("claim").GetString());
        var certificate = payload.GetProperty("certificate");
        Assert.Equal([0, 2, 3, 4, 6, 8], certificate.GetProperty("edges").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()));
        var firstEdge = FirstEdgeMatrix(certificate);
        Assert.Equal(6, firstEdge.Length);
        Assert.All(firstEdge, row => Assert.Equal(6, row.Length));
        Assert.Equal(15, firstEdge.Sum(row => row.Count(cell => cell is not null)));
        Assert.Equal([null, 0, 0, 0, 0, 0], firstEdge[0]);
        Assert.Equal([null, null, null, null, null, 5], firstEdge[4]);
        Assert.Empty(CheckAllPairsCertificate(payload, directed: true, RouteMapEdges));
    }

    [Fact]
    public async Task All_pairs_certificate_is_rejected_by_an_independent_checker_when_a_cell_is_changed()
    {
        var (_, payload) = await RunJsonAsync("run all-pairs --input g.dot --verify", ("g.dot", RouteMap));
        var tampered = JsonNode.Parse(payload.GetRawText())!;

        // From B to F the tool starts with B -> D (position 2); B -> C (position 1) leads to a path of cost 6, not 4,
        // and the path from A to F, which continues from B, breaks with it.
        tampered["certificate"]!["firstEdge"]![1]![5] = 1;

        Assert.Empty(CheckAllPairsCertificate(payload, directed: true, RouteMapEdges));
        var problems = CheckAllPairsCertificate(JsonDocument.Parse(tampered.ToJsonString()).RootElement, directed: true, RouteMapEdges);
        Assert.Equal(["A to F", "B to F"], problems.Select(problem => problem[..6]));
    }

    [Fact]
    public async Task All_pairs_certificate_of_an_undirected_graph_points_at_file_edges_in_either_direction()
    {
        var (_, payload) = await RunJsonAsync("run all-pairs --input g.dot --verify", ("g.dot", "graph { a -- b [weight=1]; b -- c [weight=2]; }"));

        var certificate = payload.GetProperty("certificate");
        var edges = certificate.GetProperty("edges").EnumerateArray().ToArray();
        Assert.Equal(2, edges.Length);
        AssertEdge(edges[0], "a", "b", 0);
        AssertEdge(edges[1], "b", "c", 1);
        var firstEdge = FirstEdgeMatrix(certificate);
        Assert.Equal([null, 0, 0], firstEdge[0]);
        Assert.Equal([1, 1, null], firstEdge[2]);
        Assert.Empty(CheckAllPairsCertificate(payload, directed: false, ("a", "b", 1), ("b", "c", 2)));
    }

    [Fact]
    public async Task All_pairs_witnesses_a_negative_cycle()
    {
        var (_, payload) = await RunJsonAsync("run all-pairs --input g.dot --verify", ("g.dot", "digraph { a -> b [weight=1]; b -> c [weight=-3]; c -> a [weight=1]; d -> a [weight=1]; }"));

        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("witnessed", payload.GetProperty("verification").GetProperty("claim").GetString());
        var certificate = payload.GetProperty("certificate");
        Assert.Equal(3, certificate.GetProperty("negativeCycle").GetArrayLength());
        Assert.Equal(0, certificate.GetProperty("edges").GetArrayLength());
        Assert.Equal(0, certificate.GetProperty("firstEdge").GetArrayLength());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" --maximize")]
    public async Task Assignment_is_proved_optimal_by_its_potentials(string objective)
    {
        var (exitCode, payload) = await RunJsonAsync($"run assignment --matrix jobs.csv{objective} --verify", ("jobs.csv", "w,paint,plumb,wire,tile\nann,4,9,7,6\nben,6,3,8,5\ncleo,5,8,2,7\n"));

        Assert.Equal(0, exitCode);
        Assert.Equal(3, payload.GetProperty("pairs").EnumerateArray().Select(pair => pair.GetProperty("column").GetString()).Distinct().Count());
        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", payload.GetProperty("verification").GetProperty("claim").GetString());
        Assert.Equal(
            payload.GetProperty("rowPotentials").EnumerateObject().Select(row => (row.Name, row.Value.GetDouble())),
            payload.GetProperty("certificate").GetProperty("rowPotentials").EnumerateObject().Select(row => (row.Name, row.Value.GetDouble())));
        Assert.Equal(4, payload.GetProperty("certificate").GetProperty("columnPotentials").EnumerateObject().Count());
    }

    [Fact]
    public async Task Assignment_with_more_rows_than_columns_is_proved_optimal()
    {
        var (_, payload) = await RunJsonAsync("run assignment --matrix m.csv --verify", ("m.csv", "w,job\nann,5\nben,2\n"));

        Assert.Equal("ben", Assert.Single(payload.GetProperty("pairs").EnumerateArray()).GetProperty("row").GetString());
        Assert.True(payload.GetProperty("verification").GetProperty("valid").GetBoolean());
    }

    [Fact]
    public void Assignment_violations_name_cells_by_row_and_column()
    {
        var plan = Assignment.Hungarian(new double[,] { { 1, 5 }, { 5, 1 } });

        var verification = VerificationPayload.From(plan.Verify(new double[,] { { 1, 5 }, { 0, 1 } }), ["ann", "ben"], ["paint", "wire"]);

        Assert.False(verification.Valid);
        Assert.Equal("optimal", verification.Claim);
        var cell = Assert.Single(verification.Violations.SelectMany(violation => violation.Edges).Distinct());
        Assert.Equal(new EdgeReference("ben", "paint", 2), cell);
        Assert.All(verification.Violations, violation => Assert.Empty(violation.Vertices));
    }

    [Fact]
    public async Task A_command_without_a_checker_refuses_verify_with_a_hint()
    {
        var (exitCode, payload) = await RunJsonAsync("run pagerank --input g.dot --verify", ("g.dot", RouteMap));

        Assert.Equal(1, exitCode);
        var error = payload.GetProperty("error");
        Assert.Equal("usage-error", error.GetProperty("code").GetString());
        Assert.Contains("run pagerank", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        var hint = error.GetProperty("hint").GetString()!;
        Assert.Contains("'--verify'", hint, StringComparison.Ordinal);
        Assert.All(GraphCli.VerifiableCommands, command => Assert.Contains(command, hint, StringComparison.Ordinal));
    }

    [Fact]
    public void Verify_shows_in_help_only_where_a_checker_exists()
    {
        var run = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser())
            .Subcommands.Single(command => command.Name == "run");

        Assert.All(run.Subcommands, command =>
        {
            var verify = command.Options.Single(option => option.Name == "--verify");
            Assert.Equal(!GraphCli.VerifiableCommands.Contains("run " + command.Name), verify.Hidden);
        });
        Assert.Contains("run bipartite", GraphCli.VerifiableCommands);
    }

    [Fact]
    public async Task Text_output_ends_with_one_verification_line()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", RouteMap);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--verify"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Equal("verification: valid (optimal)", console.OutputLines[^1]);
        Assert.Single(console.OutputLines, line => line.StartsWith("verification:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Text_output_names_the_first_violation()
    {
        using var temp = new TempDirectory();
        var first = temp.WriteFile("first.dot", "graph { a -- b; }");
        var second = temp.WriteFile("second.dot", "graph { x; y; }");
        var console = new RecordingConsole();

        await GraphCli.RunAsync(["run", "isomorphism", first, second, "--verify"], console, new FakeProcessRunner());

        Assert.StartsWith("verification: invalid (unverifiable), 1 violation: ", console.OutputLines[^1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("run shortest-path --input g.dot --source A --target F")]
    [InlineData("run topological-sort --input g.dot")]
    public async Task Without_verify_the_payload_has_no_certificate(string commandLine)
    {
        var (_, payload) = await RunJsonAsync(commandLine, ("g.dot", RouteMap));

        Assert.False(payload.TryGetProperty("certificate", out _));
        Assert.False(payload.TryGetProperty("verification", out _));
    }

    /// <summary>The edges of <see cref="RouteMap"/> in file order, with their weights.</summary>
    private static readonly (string Source, string Target, double Weight)[] RouteMapEdges =
    [
        ("A", "B", 2), ("A", "C", 6), ("B", "C", 2), ("B", "D", 2), ("C", "D", 2),
        ("C", "E", 4), ("D", "E", 1), ("D", "F", 7), ("E", "F", 1),
    ];

    private static int?[][] FirstEdgeMatrix(JsonElement certificate) =>
        [
            .. certificate.GetProperty("firstEdge").EnumerateArray()
                .Select(row => row.EnumerateArray().Select(cell => cell.ValueKind == JsonValueKind.Null ? (int?)null : cell.GetInt32()).ToArray()),
        ];

    /// <summary>
    /// Checks an all-pairs certificate from its JSON and the file's edges alone, sharing no code with the tool: the
    /// cells are <see langword="null"/> exactly on the diagonal and for unreachable pairs, every listed edge is the
    /// file edge at its index, following the first edges from a vertex reaches the target at the reported distance,
    /// and no edge gives a shorter path. Returns the problems found.
    /// </summary>
    private static List<string> CheckAllPairsCertificate(JsonElement payload, bool directed, params (string Source, string Target, double Weight)[] file)
    {
        var problems = new List<string>();
        var vertices = payload.GetProperty("vertices").EnumerateArray().Select(vertex => vertex.GetString()!).ToArray();
        var position = vertices.Select((vertex, index) => (vertex, index)).ToDictionary(pair => pair.vertex, pair => pair.index, StringComparer.Ordinal);
        var distances = payload.GetProperty("distances").EnumerateArray()
            .Select(row => row.EnumerateArray().Select(cell => cell.ValueKind == JsonValueKind.Null ? (double?)null : cell.GetDouble()).ToArray())
            .ToArray();
        var certificate = payload.GetProperty("certificate");
        var edges = certificate.GetProperty("edges").EnumerateArray()
            .Select(edge => (Source: edge.GetProperty("source").GetString()!, Target: edge.GetProperty("target").GetString()!, Index: edge.GetProperty("index").GetInt32()))
            .ToArray();
        var firstEdge = FirstEdgeMatrix(certificate);
        var n = vertices.Length;

        foreach (var edge in edges.Where(edge => edge.Index < 0 || edge.Index >= file.Length || file[edge.Index].Source != edge.Source || file[edge.Index].Target != edge.Target))
        {
            problems.Add($"edge {edge.Index} is not in the file");
        }

        for (var i = 0; i < n; i++)
        {
            if (distances[i][i] != 0)
            {
                problems.Add($"the distance from {vertices[i]} to itself is not 0");
            }

            for (var j = 0; j < n; j++)
            {
                if (i == j || distances[i][j] is null)
                {
                    if (firstEdge[i][j] is not null)
                    {
                        problems.Add($"{vertices[i]} to {vertices[j]} has a first edge but no path");
                    }

                    continue;
                }

                var current = i;
                var cost = 0d;
                for (var hop = 0; hop < n && current != j; hop++)
                {
                    if (firstEdge[current][j] is not { } cell || cell < 0 || cell >= edges.Length)
                    {
                        break;
                    }

                    var (source, target, index) = edges[cell];
                    var next = source == vertices[current] ? target : !directed && target == vertices[current] ? source : null;
                    if (next is null)
                    {
                        break;
                    }

                    cost += file[index].Weight;
                    current = position[next];
                }

                if (current != j || cost != distances[i][j])
                {
                    problems.Add($"{vertices[i]} to {vertices[j]}: the first edges do not lead to the target at distance {distances[i][j]}");
                }
            }

            var arcs = directed ? file : [.. file, .. file.Select(edge => (edge.Target, edge.Source, edge.Weight))];
            foreach (var (source, target, weight) in arcs)
            {
                if (distances[i][position[source]] is { } toSource && (distances[i][position[target]] is not { } toTarget || toSource + weight < toTarget))
                {
                    problems.Add($"{source} -> {target} gives a shorter path from {vertices[i]} to {target}");
                }
            }
        }

        return problems;
    }

    private static void AssertEdge(JsonElement edge, string source, string target, int index)
    {
        Assert.Equal(source, edge.GetProperty("source").GetString());
        Assert.Equal(target, edge.GetProperty("target").GetString());
        Assert.Equal(index, edge.GetProperty("index").GetInt32());
    }

    internal static async Task<(int ExitCode, JsonElement Payload)> RunJsonAsync(string commandLine, params (string Name, string Text)[] files)
    {
        using var temp = new TempDirectory();
        var paths = files.ToDictionary(file => file.Name, file => temp.WriteFile(file.Name, file.Text), StringComparer.Ordinal);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync([.. commandLine.Split(' ').Select(word => paths.GetValueOrDefault(word, word)), "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        return (exitCode, document.RootElement.Clone());
    }
}
