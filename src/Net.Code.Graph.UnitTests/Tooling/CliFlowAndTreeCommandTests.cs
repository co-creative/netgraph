using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// <c>run max-flow</c>, <c>run spanning-tree</c>, <c>run bipartite-matching</c> and <c>run all-pairs</c>: text and JSON
/// output, and the errors of each.
/// </summary>
public sealed class CliFlowAndTreeCommandTests
{
    private const string Network = """
        digraph {
          Warehouse -> A [capacity=10];
          Warehouse -> B [capacity=5];
          A -> B [capacity=15];
          A -> Store [capacity=4];
          B -> Store [capacity=10];
        }
        """;

    private const string Roads = """
        graph {
          a -- b [weight=4];
          b -- c [weight=1];
          a -- c [weight=2];
          c -- d [weight=5];
          x -- y [weight=3];
        }
        """;

    private const string Bipartite = """
        graph {
          U1 [left=true]; U2 [left=1]; U3 [left=true];
          V1 [left=false]; V2; V3 [left=0];
          U1 -- V1; U1 -- V2; U2 -- V2; U2 -- V3; U3 -- V1;
        }
        """;

    private const string Legs = "digraph { a -> b [weight=2]; b -> c [weight=-1]; a -> c [weight=5]; d; }";

    [Fact]
    public async Task Max_flow_prints_the_flow_and_the_cut()
    {
        var (exitCode, lines) = await RunTextAsync("run max-flow --input g.dot --source Warehouse --target Store", ("g.dot", Network));

        Assert.Equal(0, exitCode);
        Assert.Equal("source: Warehouse", lines[0]);
        Assert.Equal("target: Store", lines[1]);
        Assert.Equal("maxFlow: 14", lines[2]);
        Assert.Contains("cutEdges: A -> Store, B -> Store", lines);
        Assert.Contains("sinkSide: Store", lines);
        Assert.Contains("flow: A -> Store = 4", lines);
    }

    [Fact]
    public async Task Max_flow_as_json_has_a_cut_whose_capacity_is_the_flow()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source Warehouse --target Store", ("g.dot", Network));

        Assert.Equal(0, exitCode);
        Assert.Equal("run max-flow", payload.GetProperty("command").GetString());
        Assert.Equal(14d, payload.GetProperty("maxFlow").GetDouble());
        var cut = payload.GetProperty("minCut");
        Assert.Equal([3, 4], cut.GetProperty("edges").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()));
        Assert.Equal(["Store"], cut.GetProperty("sinkSide").EnumerateArray().Select(vertex => vertex.GetString()));
        Assert.Equal(3, cut.GetProperty("sourceSide").GetArrayLength());
        var flows = payload.GetProperty("edgeFlows").EnumerateArray().ToArray();
        Assert.All(flows, flow => Assert.True(flow.GetProperty("flow").GetDouble() > 0));
        Assert.Equal(14d, flows.Where(flow => flow.GetProperty("edge").GetProperty("target").GetString() == "Store").Sum(flow => flow.GetProperty("flow").GetDouble()));
        Assert.False(payload.TryGetProperty("verification", out _));
    }

    [Fact]
    public async Task Max_flow_leaves_out_edges_without_flow()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t", ("g.dot", "digraph { s -> t [capacity=2]; t -> s [capacity=7]; }"));

        var flow = Assert.Single(payload.GetProperty("edgeFlows").EnumerateArray());
        Assert.Equal(0, flow.GetProperty("edge").GetProperty("index").GetInt32());
    }

    [Fact]
    public async Task Max_flow_reads_capacities_from_the_named_attribute()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t --capacity-key lanes", ("g.dot", "digraph { s -> t [lanes=3, capacity=9]; }"));

        Assert.Equal(3d, payload.GetProperty("maxFlow").GetDouble());
    }

    [Fact]
    public async Task Max_flow_without_a_capacity_is_an_algorithm_error_naming_the_edge()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t", ("g.dot", "digraph { s -> a [capacity=1]; a -> t; }"));

        Assert.Equal(4, exitCode);
        var message = payload.GetProperty("error").GetProperty("message").GetString()!;
        Assert.Contains("'a' -> 't'", message, StringComparison.Ordinal);
        Assert.Contains("capacity", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Max_flow_with_a_negative_capacity_is_an_algorithm_error()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t", ("g.dot", "digraph { s -> t [capacity=-1]; }"));

        Assert.Equal(4, exitCode);
    }

    [Fact]
    public async Task Max_flow_from_a_vertex_to_itself_is_a_usage_error()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target s", ("g.dot", Network));

        Assert.Equal(1, exitCode);
        Assert.Equal("usage-error", payload.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Max_flow_on_an_undirected_graph_is_an_algorithm_error()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t", ("g.dot", "graph { s -- t [capacity=1]; }"));

        Assert.Equal(4, exitCode);
        Assert.Contains("directed", payload.GetProperty("error").GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Max_flow_with_an_unknown_source_names_the_vertex()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source Nowhere --target Store", ("g.dot", Network));

        Assert.Equal(4, exitCode);
        Assert.Contains("Nowhere", payload.GetProperty("error").GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("kruskal")]
    [InlineData("prim")]
    public async Task Spanning_tree_algorithms_give_the_same_total_weight(string algorithm)
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync($"run spanning-tree --input g.dot --algorithm {algorithm}", ("g.dot", Roads));

        Assert.Equal(0, exitCode);
        Assert.Equal(algorithm, payload.GetProperty("algorithm").GetString());
        Assert.Equal(11d, payload.GetProperty("totalWeight").GetDouble());
        Assert.Equal([1, 2, 3, 4], payload.GetProperty("edges").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()).Order());
    }

    [Fact]
    public async Task Spanning_tree_of_a_disconnected_graph_is_a_forest()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run spanning-tree --input g.dot", ("g.dot", Roads));

        Assert.Equal(0, exitCode);
        Assert.Equal(2, payload.GetProperty("componentCount").GetInt32());
        Assert.False(payload.GetProperty("isSpanningTree").GetBoolean());
    }

    [Fact]
    public async Task Spanning_tree_without_weights_counts_every_edge_as_one()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run spanning-tree --input g.dot", ("g.dot", "graph { a -- b; b -- c; c -- a; }"));

        Assert.Equal(2d, payload.GetProperty("totalWeight").GetDouble());
        Assert.True(payload.GetProperty("isSpanningTree").GetBoolean());
    }

    [Fact]
    public async Task Spanning_tree_with_some_weights_missing_is_an_algorithm_error()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run spanning-tree --input g.dot", ("g.dot", "graph { a -- b [weight=2]; b -- c; }"));

        Assert.Equal(4, exitCode);
    }

    [Fact]
    public async Task Spanning_tree_prints_its_edges_and_total()
    {
        var (exitCode, lines) = await RunTextAsync("run spanning-tree --input g.dot --algorithm prim", ("g.dot", Roads));

        Assert.Equal(0, exitCode);
        Assert.Equal(["algorithm: prim", "inputDirected: false", "totalWeight: 11", "componentCount: 2", "isSpanningTree: false"], lines.Take(5));
        Assert.Contains("edge: b -- c (1)", lines);
        Assert.Equal(9, lines.Count);
    }

    [Fact]
    public async Task Spanning_tree_rejects_an_unknown_algorithm()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run spanning-tree --input g.dot --algorithm boruvka", ("g.dot", Roads));

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public async Task Bipartite_matching_finds_a_maximum_matching_with_an_equal_cover()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot", ("g.dot", Bipartite));

        Assert.Equal(0, exitCode);
        Assert.Equal(3, payload.GetProperty("size").GetInt32());
        Assert.Equal(3, payload.GetProperty("edges").GetArrayLength());
        Assert.Equal(3, payload.GetProperty("vertexCover").GetArrayLength());
        Assert.Equal(["U1", "U2", "U3"], payload.GetProperty("left").EnumerateArray().Select(vertex => vertex.GetString()));
    }

    [Fact]
    public async Task Bipartite_matching_takes_the_left_side_from_an_attribute()
    {
        const string Graph = "graph { V1 [side=1]; V2 [side=true]; U1 -- V1; U1 -- V2; U2 -- V2; }";

        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot --left-key side", ("g.dot", Graph));

        Assert.Equal(0, exitCode);
        Assert.Equal(["V1", "V2"], payload.GetProperty("left").EnumerateArray().Select(vertex => vertex.GetString()));
        Assert.Equal(["U1", "U2"], payload.GetProperty("right").EnumerateArray().Select(vertex => vertex.GetString()));
        Assert.Equal(2, payload.GetProperty("size").GetInt32());
    }

    [Fact]
    public async Task Bipartite_matching_rejects_an_attribute_value_that_is_not_true_or_false()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot --left-key side", ("g.dot", "graph { a [side=yes]; a -- b; }"));

        Assert.Equal(4, exitCode);
        var message = payload.GetProperty("error").GetProperty("message").GetString()!;
        Assert.Contains("'a'", message, StringComparison.Ordinal);
        Assert.Contains("yes", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Bipartite_matching_rejects_an_edge_inside_one_side()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot --left-key side", ("g.dot", "graph { a [side=1]; b [side=1]; a -- b; }"));

        Assert.Equal(4, exitCode);
    }

    [Fact]
    public async Task Bipartite_matching_on_a_triangle_is_an_algorithm_error_whose_hint_names_the_cycle()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot", ("g.dot", "graph { a -- b; b -- c; c -- a; }"));

        Assert.Equal(4, exitCode);
        var error = payload.GetProperty("error");
        Assert.Equal("algorithm-error", error.GetProperty("code").GetString());
        var hint = error.GetProperty("hint").GetString()!;
        Assert.All(["a", "b", "c"], vertex => Assert.Contains(vertex, hint, StringComparison.Ordinal));
        Assert.Contains("graph run bipartite", hint, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Bipartite_matching_prints_the_sides_and_the_matched_pairs()
    {
        var (exitCode, lines) = await RunTextAsync("run bipartite-matching --input g.dot", ("g.dot", Bipartite));

        Assert.Equal(0, exitCode);
        Assert.Equal(["inputDirected: false", "left: U1, U2, U3", "right: V1, V2, V3", "matchingSize: 3"], lines.Take(4));
        Assert.Equal(3, lines.Count(line => line.StartsWith("match: ", StringComparison.Ordinal)));
        Assert.StartsWith("vertexCover: ", lines[^1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("floyd-warshall")]
    [InlineData("johnson")]
    public async Task All_pairs_writes_the_distance_matrix_with_null_for_unreachable(string algorithm)
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync($"run all-pairs --input g.dot --algorithm {algorithm}", ("g.dot", Legs));

        Assert.Equal(0, exitCode);
        Assert.Equal(algorithm, payload.GetProperty("algorithm").GetString());
        Assert.Equal(["a", "b", "c", "d"], payload.GetProperty("vertices").EnumerateArray().Select(vertex => vertex.GetString()));
        var distances = payload.GetProperty("distances");
        Assert.Equal(1d, distances[0][2].GetDouble());
        Assert.Equal(0d, distances[3][3].GetDouble());
        Assert.Equal(JsonValueKind.Null, distances[2][0].ValueKind);
        Assert.Equal(JsonValueKind.Null, distances[0][3].ValueKind);
        Assert.Equal(0, payload.GetProperty("negativeCycle").GetArrayLength());
    }

    [Fact]
    public async Task All_pairs_reports_a_negative_cycle_with_floyd_warshall()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot", ("g.dot", "digraph { a -> b [weight=1]; b -> c [weight=-3]; c -> a [weight=1]; }"));

        Assert.Equal(0, exitCode);
        Assert.Equal([0, 1, 2], payload.GetProperty("negativeCycle").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()).Order());
        Assert.Equal(0, payload.GetProperty("distances").GetArrayLength());
    }

    [Fact]
    public async Task All_pairs_with_johnson_on_a_negative_cycle_points_to_floyd_warshall()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot --algorithm johnson", ("g.dot", "digraph { a -> b [weight=1]; b -> a [weight=-3]; }"));

        Assert.Equal(4, exitCode);
        Assert.Contains("floyd-warshall", payload.GetProperty("error").GetProperty("hint").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task All_pairs_reads_an_undirected_edge_in_both_directions()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot", ("g.dot", "graph { a -- b [weight=2]; }"));

        Assert.Equal(2d, payload.GetProperty("distances")[1][0].GetDouble());
    }

    [Fact]
    public async Task All_pairs_above_the_vertex_cap_is_a_usage_error_before_computing()
    {
        var graph = "digraph { " + string.Concat(Enumerable.Range(0, 2000).Select(index => $"v{index} -> v{index + 1} [weight=1]; ")) + "}";

        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot", ("g.dot", graph));

        Assert.Equal(1, exitCode);
        var hint = payload.GetProperty("error").GetProperty("hint").GetString()!;
        Assert.Contains("--max-vertices", hint, StringComparison.Ordinal);
        Assert.Contains("shortest-path", hint, StringComparison.Ordinal);
    }

    [Fact]
    public async Task All_pairs_takes_a_higher_cap()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot --max-vertices 3", ("g.dot", Legs));
        var (otherExitCode, _) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot --max-vertices 4", ("g.dot", Legs));

        Assert.Equal(1, exitCode);
        Assert.Equal(0, otherExitCode);
    }

    [Fact]
    public async Task All_pairs_prints_a_row_per_vertex()
    {
        var (exitCode, lines) = await RunTextAsync("run all-pairs --input g.dot", ("g.dot", Legs));

        Assert.Equal(0, exitCode);
        Assert.Equal(
            ["algorithm: floyd-warshall", "inputDirected: true", "vertices: 4", "from a: a=0, b=2, c=1", "from b: b=0, c=-1", "from c: c=0", "from d: d=0"],
            lines);
    }

    internal static async Task<(int ExitCode, List<string> Lines)> RunTextAsync(string commandLine, params (string Name, string Text)[] files)
    {
        using var temp = new TempDirectory();
        var paths = files.ToDictionary(file => file.Name, file => temp.WriteFile(file.Name, file.Text), StringComparer.Ordinal);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync([.. commandLine.Split(' ').Select(word => paths.GetValueOrDefault(word, word))], console, new FakeProcessRunner());

        return (exitCode, console.OutputLines);
    }
}
