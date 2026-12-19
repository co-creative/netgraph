using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// The overlays of the approved <c>--json</c> payloads in <c>Tooling/JsonSnapshots</c>, drawn over the sample graphs
/// they were computed on.
/// </summary>
public sealed class CliOverlayMappingTests
{
    public static TheoryData<string, string> MappedCases()
    {
        var data = new TheoryData<string, string>();
        foreach (var row in CliJsonSnapshotTests.Cases)
        {
            var (name, commandLine) = ((string)row[0], (string)row[1]);
            if (GraphCli.ResultOverlays.Commands.Contains(string.Join(' ', commandLine.Split(' ').Take(2))))
            {
                data.Add(name, commandLine);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(MappedCases))]
    public void Every_supported_payload_becomes_an_overlay_of_its_graph(string name, string commandLine)
    {
        var (overlay, graph) = Map(name, commandLine);

        Assert.Equal(commandLine.Split(' ')[1], overlay.Name);
        Assert.True(overlay.Vertices.Count + overlay.Edges.Count + overlay.Groups.Count > 0, "The overlay marks nothing.");
        var html = graph.IsDirected
            ? GraphView.ToHtml(graph.DirectedGraph!, new GraphViewOptions<string, AttributedEdge> { Overlays = [overlay] })
            : GraphView.ToHtml(graph.UndirectedGraph!, new GraphViewOptions<string, AttributedEdge> { Overlays = [overlay] });
        Assert.Contains("\"overlays\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_command_with_an_overlay_has_a_case()
    {
        var covered = MappedCases().Select(row => string.Join(' ', ((string)row[1]).Split(' ').Take(2))).ToHashSet(StringComparer.Ordinal);

        Assert.All(GraphCli.ResultOverlays.Commands, command => Assert.Contains(command, covered));
    }

    [Fact]
    public void A_verified_shortest_path_is_its_parent_edges_with_distances_and_a_verdict()
    {
        var (overlay, graph) = Map("shortest-path-dijkstra-verify", "run shortest-path --input route-map.dot --source A --target F --verify");

        Assert.Equal(GraphOverlayKind.Path, overlay.Kind);
        Assert.Equal(overlay.Vertices.Count - 1, overlay.Edges.Count);
        Assert.All(overlay.Edges, edge => Assert.Contains(edge, graph.Edges));
        Assert.Equal("0", overlay.VertexLabels["A"]);
        Assert.Equal(overlay.Vertices.Count, overlay.VertexLabels.Count);
        Assert.True(overlay.Verification!.IsValid);
        Assert.Equal(CertificateClaim.Optimal, overlay.Verification.Claim);
    }

    [Fact]
    public void A_path_without_a_certificate_marks_the_edges_between_its_vertices_and_labels_its_ends()
    {
        var (overlay, _) = Map("shortest-path-dijkstra", "run shortest-path --input route-map.dot --source A --target F");

        Assert.Equal(GraphOverlayKind.Path, overlay.Kind);
        Assert.True(overlay.Edges.Count >= overlay.Vertices.Count - 1);
        Assert.Equal(["A", "F"], overlay.VertexLabels.Keys.Order());
        Assert.Null(overlay.Verification);
    }

    [Fact]
    public void A_cycle_is_ordered_with_a_certificate_and_the_vertices_on_cycles_without()
    {
        var (ordered, _) = Map("topological-sort-cycle-verify", "run topological-sort --input walks-and-cycles.dot --verify");
        var (unordered, _) = Map("topological-sort-cycle", "run topological-sort --input walks-and-cycles.dot");

        Assert.Equal(GraphOverlayKind.Cycle, ordered.Kind);
        Assert.Equal(ordered.Vertices.Count, ordered.Edges.Count);
        Assert.Equal(CertificateClaim.Witnessed, ordered.Verification!.Claim);
        Assert.Equal(GraphOverlayKind.Highlight, unordered.Kind);
        Assert.NotEmpty(unordered.Edges);
    }

    [Fact]
    public void A_max_flow_is_its_min_cut_with_both_sides()
    {
        var (overlay, graph) = Map("max-flow-verify", "run max-flow --input flow-network.dot --source Warehouse --target Store --verify");

        Assert.Equal(GraphOverlayKind.Cut, overlay.Kind);
        Assert.Equal(2, overlay.Groups.Count);
        Assert.Equal(graph.Vertices.Count, overlay.Groups.Sum(group => group.Count));
        Assert.NotEmpty(overlay.Edges);
    }

    [Fact]
    public void Partitions_become_groups()
    {
        Assert.Equal(GraphOverlayKind.Partition, Map("components-weak", "run components --input flights.dot").Overlay.Kind);
        var (bipartite, _) = Map("bipartite", "run bipartite --input matching-bipartite.dot");
        Assert.Equal(2, bipartite.Groups.Count);
        Assert.Equal(GraphOverlayKind.Cycle, Map("bipartite-odd-cycle-verify", "run bipartite --input walks-and-cycles.dot --verify").Overlay.Kind);
    }

    [Fact]
    public void An_edge_reference_to_another_graph_is_a_usage_error()
    {
        using var temp = new TempDirectory();
        var graph = GraphReader.Read("digraph { x -> y }", "other.dot");
        var json = File.ReadAllText(Path.Combine(CliJsonSnapshotTests.SnapshotFolder, "spanning-tree.json"));
        var source = GraphCli.ResultOverlays.Parse(json, "tree.json");

        var exception = Assert.ThrowsAny<Exception>(() => GraphCli.ResultOverlays.ToOverlay(source, "spanning-tree", graph));

        Assert.Contains("another graph", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Payloads_that_are_not_results_are_refused()
    {
        Assert.Contains("schema version 1", Assert.ThrowsAny<Exception>(() => GraphCli.ResultOverlays.Parse("{\"schemaVersion\":2,\"command\":\"run bridges\"}", "x.json")).Message, StringComparison.Ordinal);
        Assert.Contains("not a JSON payload", Assert.ThrowsAny<Exception>(() => GraphCli.ResultOverlays.Parse("digraph { }", "x.json")).Message, StringComparison.Ordinal);
        var pagerank = File.ReadAllText(Path.Combine(CliJsonSnapshotTests.SnapshotFolder, "pagerank.json"));
        var unsupported = Assert.ThrowsAny<Exception>(() => GraphCli.ResultOverlays.Parse(pagerank, "rank.json"));
        Assert.Contains("'run pagerank' has no overlay", unsupported.Message, StringComparison.Ordinal);
        Assert.Contains("run shortest-path", unsupported.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_solve_payload_maps_through_the_command_it_ran_with_its_verification()
    {
        var console = new RecordingConsole();
        var input = Path.Combine(CliJsonSnapshotTests.SampleFolder, "route-map.dot");
        var exitCode = await GraphCli.RunAsync(["solve", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--json"], console, new FakeProcessRunner(), browser: new RecordingBrowser());
        Assert.Equal(0, exitCode);

        var source = GraphCli.ResultOverlays.Parse(console.OutputText, "solve.json");
        var overlay = GraphCli.ResultOverlays.ToOverlay(source, "shortest-path", GraphReader.ReadFile(input));

        Assert.Equal("run shortest-path", source.Command);
        Assert.Equal(GraphOverlayKind.Path, overlay.Kind);
        Assert.True(overlay.Verification!.IsValid);
    }

    [Fact]
    public void Highlights_take_vertices_and_edges_in_either_notation()
    {
        var directed = GraphReader.Read("digraph { A -> B; B -> F; F -> A }", "g.dot");

        var overlay = GraphCli.ResultOverlays.Highlight("A->B, B--F ,F", "highlight", directed);

        Assert.Equal(["F"], overlay.Vertices);
        Assert.Equal([directed.Edges[0], directed.Edges[1]], overlay.Edges);
        Assert.Contains("'B->A'", Assert.ThrowsAny<Exception>(() => GraphCli.ResultOverlays.Highlight("B->A", "h", GraphReader.Read("digraph { A -> B }", "g.dot"))).Message, StringComparison.Ordinal);
        Assert.Contains("'Q'", Assert.ThrowsAny<Exception>(() => GraphCli.ResultOverlays.Highlight("A,Q", "h", directed)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"schemaVersion":1,"command":42}""")]
    [InlineData("""{"schemaVersion":1,"command":"solve","choice":{"runCommand":"graph"},"result":{}}""")]
    [InlineData("""{"schemaVersion":1,"command":"solve","choice":{"runCommand":"graph run shortest-path"},"result":{"path":"A"}}""")]
    [InlineData("""{"schemaVersion":1,"command":"run shortest-path","path":{"A":1}}""")]
    public void A_malformed_payload_is_a_usage_error(string json)
    {
        var exception = Assert.ThrowsAny<Exception>(() => GraphCli.ResultOverlays.Parse(json, "bad.json"));

        Assert.Equal("CliException", exception.GetType().Name);
        Assert.Contains("'bad.json'", exception.Message, StringComparison.Ordinal);
    }

    private static (GraphOverlay<string, AttributedEdge> Overlay, GraphDocument Graph) Map(string name, string commandLine)
    {
        using var temp = new TempDirectory();
        var args = CliJsonSnapshotTests.Arguments(commandLine, temp);
        var graph = GraphReader.ReadFile(args[Array.IndexOf(args, "--input") + 1]);
        var json = File.ReadAllText(Path.Combine(CliJsonSnapshotTests.SnapshotFolder, name + ".json"));

        var source = GraphCli.ResultOverlays.Parse(json, name + ".json");
        return (GraphCli.ResultOverlays.ToOverlay(source, commandLine.Split(' ')[1], graph), graph);
    }
}
