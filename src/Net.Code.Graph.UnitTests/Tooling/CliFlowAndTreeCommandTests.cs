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

    [Test]
    public async Task Max_flow_prints_the_flow_and_the_cut()
    {
        var (exitCode, lines) = await RunTextAsync("run max-flow --input g.dot --source Warehouse --target Store", ("g.dot", Network));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(lines[0]).IsEqualTo("source: Warehouse");
        await Assert.That(lines[1]).IsEqualTo("target: Store");
        await Assert.That(lines[2]).IsEqualTo("maxFlow: 14");
        await Assert.That(lines).Contains("cutEdges: A -> Store, B -> Store");
        await Assert.That(lines).Contains("sinkSide: Store");
        await Assert.That(lines).Contains("flow: A -> Store = 4");
    }

    [Test]
    public async Task Max_flow_as_json_has_a_cut_whose_capacity_is_the_flow()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source Warehouse --target Store", ("g.dot", Network));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("command").GetString()).IsEqualTo("run max-flow");
        await Assert.That(payload.GetProperty("maxFlow").GetDouble()).IsEqualTo(14d);
        var cut = payload.GetProperty("minCut");
        await Assert.That(cut.GetProperty("edges").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32())).IsEquivalentTo([3, 4], CollectionOrdering.Matching);
        await Assert.That(cut.GetProperty("sinkSide").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["Store"], CollectionOrdering.Matching);
        await Assert.That(cut.GetProperty("sourceSide").GetArrayLength()).IsEqualTo(3);
        var flows = payload.GetProperty("edgeFlows").EnumerateArray().ToArray();
        foreach (var flow in flows)
        {
            await Assert.That(flow.GetProperty("flow").GetDouble() > 0).IsTrue();
        }
        await Assert.That(flows.Where(flow => flow.GetProperty("edge").GetProperty("target").GetString() == "Store").Sum(flow => flow.GetProperty("flow").GetDouble())).IsEqualTo(14d);
        await Assert.That(payload.TryGetProperty("verification", out _)).IsFalse();
    }

    [Test]
    public async Task Max_flow_leaves_out_edges_without_flow()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t", ("g.dot", "digraph { s -> t [capacity=2]; t -> s [capacity=7]; }"));

        var flow = await Assert.That(payload.GetProperty("edgeFlows").EnumerateArray()).HasSingleItem();
        await Assert.That(flow.GetProperty("edge").GetProperty("index").GetInt32()).IsEqualTo(0);
    }

    [Test]
    public async Task Max_flow_reads_capacities_from_the_named_attribute()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t --capacity-key lanes", ("g.dot", "digraph { s -> t [lanes=3, capacity=9]; }"));

        await Assert.That(payload.GetProperty("maxFlow").GetDouble()).IsEqualTo(3d);
    }

    [Test]
    public async Task Max_flow_without_a_capacity_is_an_algorithm_error_naming_the_edge()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t", ("g.dot", "digraph { s -> a [capacity=1]; a -> t; }"));

        await Assert.That(exitCode).IsEqualTo(4);
        var message = payload.GetProperty("error").GetProperty("message").GetString()!;
        await Assert.That(message).Contains("'a' -> 't'");
        await Assert.That(message).Contains("capacity");
    }

    [Test]
    public async Task Max_flow_with_a_negative_capacity_is_an_algorithm_error()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t", ("g.dot", "digraph { s -> t [capacity=-1]; }"));

        await Assert.That(exitCode).IsEqualTo(4);
    }

    [Test]
    public async Task Max_flow_from_a_vertex_to_itself_is_a_usage_error()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target s", ("g.dot", Network));

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(payload.GetProperty("error").GetProperty("code").GetString()).IsEqualTo("usage-error");
    }

    [Test]
    public async Task Max_flow_on_an_undirected_graph_is_an_algorithm_error()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source s --target t", ("g.dot", "graph { s -- t [capacity=1]; }"));

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(payload.GetProperty("error").GetProperty("message").GetString()).Contains("directed");
    }

    [Test]
    public async Task Max_flow_with_an_unknown_source_names_the_vertex()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run max-flow --input g.dot --source Nowhere --target Store", ("g.dot", Network));

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(payload.GetProperty("error").GetProperty("message").GetString()).Contains("Nowhere");
    }

    [Test]
    [Arguments("kruskal")]
    [Arguments("prim")]
    public async Task Spanning_tree_algorithms_give_the_same_total_weight(string algorithm)
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync($"run spanning-tree --input g.dot --algorithm {algorithm}", ("g.dot", Roads));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("algorithm").GetString()).IsEqualTo(algorithm);
        await Assert.That(payload.GetProperty("totalWeight").GetDouble()).IsEqualTo(11d);
        await Assert.That(payload.GetProperty("edges").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()).Order()).IsEquivalentTo([1, 2, 3, 4], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Spanning_tree_of_a_disconnected_graph_is_a_forest()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run spanning-tree --input g.dot", ("g.dot", Roads));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("componentCount").GetInt32()).IsEqualTo(2);
        await Assert.That(payload.GetProperty("isSpanningTree").GetBoolean()).IsFalse();
    }

    [Test]
    public async Task Spanning_tree_without_weights_counts_every_edge_as_one()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run spanning-tree --input g.dot", ("g.dot", "graph { a -- b; b -- c; c -- a; }"));

        await Assert.That(payload.GetProperty("totalWeight").GetDouble()).IsEqualTo(2d);
        await Assert.That(payload.GetProperty("isSpanningTree").GetBoolean()).IsTrue();
    }

    [Test]
    public async Task Spanning_tree_with_some_weights_missing_is_an_algorithm_error()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run spanning-tree --input g.dot", ("g.dot", "graph { a -- b [weight=2]; b -- c; }"));

        await Assert.That(exitCode).IsEqualTo(4);
    }

    [Test]
    public async Task Spanning_tree_prints_its_edges_and_total()
    {
        var (exitCode, lines) = await RunTextAsync("run spanning-tree --input g.dot --algorithm prim", ("g.dot", Roads));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(lines.Take(5)).IsEquivalentTo(["algorithm: prim", "inputDirected: false", "totalWeight: 11", "componentCount: 2", "isSpanningTree: false"], CollectionOrdering.Matching);
        await Assert.That(lines).Contains("edge: b -- c (1)");
        await Assert.That(lines.Count).IsEqualTo(9);
    }

    [Test]
    public async Task Spanning_tree_rejects_an_unknown_algorithm()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run spanning-tree --input g.dot --algorithm boruvka", ("g.dot", Roads));

        await Assert.That(exitCode).IsEqualTo(1);
    }

    [Test]
    public async Task Bipartite_matching_finds_a_maximum_matching_with_an_equal_cover()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot", ("g.dot", Bipartite));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("size").GetInt32()).IsEqualTo(3);
        await Assert.That(payload.GetProperty("edges").GetArrayLength()).IsEqualTo(3);
        await Assert.That(payload.GetProperty("vertexCover").GetArrayLength()).IsEqualTo(3);
        await Assert.That(payload.GetProperty("left").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["U1", "U2", "U3"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Bipartite_matching_takes_the_left_side_from_an_attribute()
    {
        const string Graph = "graph { V1 [side=1]; V2 [side=true]; U1 -- V1; U1 -- V2; U2 -- V2; }";

        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot --left-key side", ("g.dot", Graph));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("left").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["V1", "V2"], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("right").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["U1", "U2"], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("size").GetInt32()).IsEqualTo(2);
    }

    [Test]
    public async Task Bipartite_matching_rejects_an_attribute_value_that_is_not_true_or_false()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot --left-key side", ("g.dot", "graph { a [side=yes]; a -- b; }"));

        await Assert.That(exitCode).IsEqualTo(4);
        var message = payload.GetProperty("error").GetProperty("message").GetString()!;
        await Assert.That(message).Contains("'a'");
        await Assert.That(message).Contains("yes");
    }

    [Test]
    public async Task Bipartite_matching_rejects_an_edge_inside_one_side()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot --left-key side", ("g.dot", "graph { a [side=1]; b [side=1]; a -- b; }"));

        await Assert.That(exitCode).IsEqualTo(4);
    }

    [Test]
    public async Task Bipartite_matching_on_a_triangle_is_an_algorithm_error_whose_hint_names_the_cycle()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run bipartite-matching --input g.dot", ("g.dot", "graph { a -- b; b -- c; c -- a; }"));

        await Assert.That(exitCode).IsEqualTo(4);
        var error = payload.GetProperty("error");
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("algorithm-error");
        var hint = error.GetProperty("hint").GetString()!;
        foreach (var vertex in (string[])["a", "b", "c"])
        {
            await Assert.That(hint).Contains(vertex);
        }
        await Assert.That(hint).Contains("graph run bipartite");
    }

    [Test]
    public async Task Bipartite_matching_prints_the_sides_and_the_matched_pairs()
    {
        var (exitCode, lines) = await RunTextAsync("run bipartite-matching --input g.dot", ("g.dot", Bipartite));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(lines.Take(4)).IsEquivalentTo(["inputDirected: false", "left: U1, U2, U3", "right: V1, V2, V3", "matchingSize: 3"], CollectionOrdering.Matching);
        await Assert.That(lines.Count(line => line.StartsWith("match: ", StringComparison.Ordinal))).IsEqualTo(3);
        await Assert.That(lines[^1]).StartsWith("vertexCover: ");
    }

    [Test]
    [Arguments("floyd-warshall")]
    [Arguments("johnson")]
    public async Task All_pairs_writes_the_distance_matrix_with_null_for_unreachable(string algorithm)
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync($"run all-pairs --input g.dot --algorithm {algorithm}", ("g.dot", Legs));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("algorithm").GetString()).IsEqualTo(algorithm);
        await Assert.That(payload.GetProperty("vertices").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["a", "b", "c", "d"], CollectionOrdering.Matching);
        var distances = payload.GetProperty("distances");
        await Assert.That(distances[0][2].GetDouble()).IsEqualTo(1d);
        await Assert.That(distances[3][3].GetDouble()).IsEqualTo(0d);
        await Assert.That(distances[2][0].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(distances[0][3].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(payload.GetProperty("negativeCycle").GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    public async Task All_pairs_reports_a_negative_cycle_with_floyd_warshall()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot", ("g.dot", "digraph { a -> b [weight=1]; b -> c [weight=-3]; c -> a [weight=1]; }"));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("negativeCycle").EnumerateArray().Select(edge => edge.GetProperty("index").GetInt32()).Order()).IsEquivalentTo([0, 1, 2], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("distances").GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    public async Task All_pairs_with_johnson_on_a_negative_cycle_points_to_floyd_warshall()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot --algorithm johnson", ("g.dot", "digraph { a -> b [weight=1]; b -> a [weight=-3]; }"));

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(payload.GetProperty("error").GetProperty("hint").GetString()).Contains("floyd-warshall");
    }

    [Test]
    public async Task All_pairs_reads_an_undirected_edge_in_both_directions()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot", ("g.dot", "graph { a -- b [weight=2]; }"));

        await Assert.That(payload.GetProperty("distances")[1][0].GetDouble()).IsEqualTo(2d);
    }

    [Test]
    public async Task All_pairs_above_the_vertex_cap_is_a_usage_error_before_computing()
    {
        var graph = "digraph { " + string.Concat(Enumerable.Range(0, 2000).Select(index => $"v{index} -> v{index + 1} [weight=1]; ")) + "}";

        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot", ("g.dot", graph));

        await Assert.That(exitCode).IsEqualTo(1);
        var hint = payload.GetProperty("error").GetProperty("hint").GetString()!;
        await Assert.That(hint).Contains("--max-vertices");
        await Assert.That(hint).Contains("shortest-path");
    }

    [Test]
    public async Task All_pairs_takes_a_higher_cap()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot --max-vertices 3", ("g.dot", Legs));
        var (otherExitCode, _) = await CliVerifyTests.RunJsonAsync("run all-pairs --input g.dot --max-vertices 4", ("g.dot", Legs));

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(otherExitCode).IsEqualTo(0);
    }

    [Test]
    public async Task All_pairs_prints_a_row_per_vertex()
    {
        var (exitCode, lines) = await RunTextAsync("run all-pairs --input g.dot", ("g.dot", Legs));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(lines).IsEquivalentTo(["algorithm: floyd-warshall", "inputDirected: true", "vertices: 4", "from a: a=0, b=2, c=1", "from b: b=0, c=-1", "from c: c=0", "from d: d=0"], CollectionOrdering.Matching);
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
