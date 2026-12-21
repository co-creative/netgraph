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
    public static IEnumerable<(string, string)> MappedCases()
    {
        var data = new List<(string, string)>();
        foreach (var row in CliJsonSnapshotTests.Cases)
        {
            var (name, commandLine) = (row.Item1, row.Item2);
            if (GraphCli.ResultOverlays.Commands.Contains(string.Join(' ', commandLine.Split(' ').Take(2))))
            {
                data.Add((name, commandLine));
            }
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(MappedCases))]
    public async Task Every_supported_payload_becomes_an_overlay_of_its_graph(string name, string commandLine)
    {
        var (overlay, graph) = Map(name, commandLine);

        await Assert.That(overlay.Name).IsEqualTo(commandLine.Split(' ')[1]);
        await Assert.That(overlay.Vertices.Count + overlay.Edges.Count + overlay.Groups.Count > 0).IsTrue().Because("The overlay marks nothing.");
        var html = graph.IsDirected
            ? GraphView.ToHtml(graph.DirectedGraph!, new GraphViewOptions<string, AttributedEdge> { Overlays = [overlay] })
            : GraphView.ToHtml(graph.UndirectedGraph!, new GraphViewOptions<string, AttributedEdge> { Overlays = [overlay] });
        await Assert.That(html).Contains("\"overlays\"");
    }

    [Test]
    public async Task Every_command_with_an_overlay_has_a_case()
    {
        var covered = MappedCases().Select(row => string.Join(' ', row.Item2.Split(' ').Take(2))).ToHashSet(StringComparer.Ordinal);

        foreach (var command in GraphCli.ResultOverlays.Commands)
        {
            await Assert.That(covered).Contains(command);
        }
    }

    [Test]
    public async Task A_verified_shortest_path_is_its_parent_edges_with_distances_and_a_verdict()
    {
        var (overlay, graph) = Map("shortest-path-dijkstra-verify", "run shortest-path --input route-map.dot --source A --target F --verify");

        await Assert.That(overlay.Kind).IsEqualTo(GraphOverlayKind.Path);
        await Assert.That(overlay.Edges.Count).IsEqualTo(overlay.Vertices.Count - 1);
        foreach (var edge in overlay.Edges)
        {
            await Assert.That(graph.Edges).Contains(edge);
        }
        await Assert.That(overlay.VertexLabels["A"]).IsEqualTo("0");
        await Assert.That(overlay.VertexLabels.Count).IsEqualTo(overlay.Vertices.Count);
        await Assert.That(overlay.Verification!.IsValid).IsTrue();
        await Assert.That(overlay.Verification.Claim).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public async Task A_path_without_a_certificate_marks_the_edges_between_its_vertices_and_labels_its_ends()
    {
        var (overlay, _) = Map("shortest-path-dijkstra", "run shortest-path --input route-map.dot --source A --target F");

        await Assert.That(overlay.Kind).IsEqualTo(GraphOverlayKind.Path);
        await Assert.That(overlay.Edges.Count >= overlay.Vertices.Count - 1).IsTrue();
        await Assert.That(overlay.VertexLabels.Keys.Order()).IsEquivalentTo(["A", "F"], CollectionOrdering.Matching);
        await Assert.That(overlay.Verification).IsNull();
    }

    [Test]
    public async Task A_cycle_is_ordered_with_a_certificate_and_the_vertices_on_cycles_without()
    {
        var (ordered, _) = Map("topological-sort-cycle-verify", "run topological-sort --input walks-and-cycles.dot --verify");
        var (unordered, _) = Map("topological-sort-cycle", "run topological-sort --input walks-and-cycles.dot");

        await Assert.That(ordered.Kind).IsEqualTo(GraphOverlayKind.Cycle);
        await Assert.That(ordered.Edges.Count).IsEqualTo(ordered.Vertices.Count);
        await Assert.That(ordered.Verification!.Claim).IsEqualTo(CertificateClaim.Witnessed);
        await Assert.That(unordered.Kind).IsEqualTo(GraphOverlayKind.Highlight);
        await Assert.That(unordered.Edges).IsNotEmpty();
    }

    [Test]
    public async Task A_max_flow_is_its_min_cut_with_both_sides()
    {
        var (overlay, graph) = Map("max-flow-verify", "run max-flow --input flow-network.dot --source Warehouse --target Store --verify");

        await Assert.That(overlay.Kind).IsEqualTo(GraphOverlayKind.Cut);
        await Assert.That(overlay.Groups.Count).IsEqualTo(2);
        await Assert.That(overlay.Groups.Sum(group => group.Count)).IsEqualTo(graph.Vertices.Count);
        await Assert.That(overlay.Edges).IsNotEmpty();
    }

    [Test]
    public async Task Partitions_become_groups()
    {
        await Assert.That(Map("components-weak", "run components --input flights.dot").Overlay.Kind).IsEqualTo(GraphOverlayKind.Partition);
        var (bipartite, _) = Map("bipartite", "run bipartite --input matching-bipartite.dot");
        await Assert.That(bipartite.Groups.Count).IsEqualTo(2);
        await Assert.That(Map("bipartite-odd-cycle-verify", "run bipartite --input walks-and-cycles.dot --verify").Overlay.Kind).IsEqualTo(GraphOverlayKind.Cycle);
    }

    [Test]
    public async Task An_edge_reference_to_another_graph_is_a_usage_error()
    {
        using var temp = new TempDirectory();
        var graph = GraphReader.Read("digraph { x -> y }", "other.dot");
        var json = File.ReadAllText(Path.Combine(CliJsonSnapshotTests.SnapshotFolder, "spanning-tree.json"));
        var source = GraphCli.ResultOverlays.Parse(json, "tree.json");

        var exception = Assert.Throws<Exception>(() => GraphCli.ResultOverlays.ToOverlay(source, "spanning-tree", graph));

        await Assert.That(exception.Message).Contains("another graph");
    }

    [Test]
    public async Task Payloads_that_are_not_results_are_refused()
    {
        await Assert.That(Assert.Throws<Exception>(() => GraphCli.ResultOverlays.Parse("{\"schemaVersion\":2,\"command\":\"run bridges\"}", "x.json")).Message).Contains("schema version 1");
        await Assert.That(Assert.Throws<Exception>(() => GraphCli.ResultOverlays.Parse("digraph { }", "x.json")).Message).Contains("not a JSON payload");
        var pagerank = File.ReadAllText(Path.Combine(CliJsonSnapshotTests.SnapshotFolder, "pagerank.json"));
        var unsupported = Assert.Throws<Exception>(() => GraphCli.ResultOverlays.Parse(pagerank, "rank.json"));
        await Assert.That(unsupported.Message).Contains("'run pagerank' has no overlay");
        await Assert.That(unsupported.Message).Contains("run shortest-path");
    }

    [Test]
    public async Task A_solve_payload_maps_through_the_command_it_ran_with_its_verification()
    {
        var console = new RecordingConsole();
        var input = Path.Combine(CliJsonSnapshotTests.SampleFolder, "route-map.dot");
        var exitCode = await GraphCli.RunAsync(["solve", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--json"], console, new FakeProcessRunner(), browser: new RecordingBrowser());
        await Assert.That(exitCode).IsEqualTo(0);

        var source = GraphCli.ResultOverlays.Parse(console.OutputText, "solve.json");
        var overlay = GraphCli.ResultOverlays.ToOverlay(source, "shortest-path", GraphReader.ReadFile(input));

        await Assert.That(source.Command).IsEqualTo("run shortest-path");
        await Assert.That(overlay.Kind).IsEqualTo(GraphOverlayKind.Path);
        await Assert.That(overlay.Verification!.IsValid).IsTrue();
    }

    [Test]
    public async Task Highlights_take_vertices_and_edges_in_either_notation()
    {
        var directed = GraphReader.Read("digraph { A -> B; B -> F; F -> A }", "g.dot");

        var overlay = GraphCli.ResultOverlays.Highlight("A->B, B--F ,F", "highlight", directed);

        await Assert.That(overlay.Vertices).IsEquivalentTo(["F"], CollectionOrdering.Matching);
        await Assert.That(overlay.Edges).IsEquivalentTo([directed.Edges[0], directed.Edges[1]], CollectionOrdering.Matching);
        await Assert.That(Assert.Throws<Exception>(() => GraphCli.ResultOverlays.Highlight("B->A", "h", GraphReader.Read("digraph { A -> B }", "g.dot"))).Message).Contains("'B->A'");
        await Assert.That(Assert.Throws<Exception>(() => GraphCli.ResultOverlays.Highlight("A,Q", "h", directed)).Message).Contains("'Q'");
    }

    [Test]
    [Arguments("""{"schemaVersion":1,"command":42}""")]
    [Arguments("""{"schemaVersion":1,"command":"solve","choice":{"runCommand":"graph"},"result":{}}""")]
    [Arguments("""{"schemaVersion":1,"command":"solve","choice":{"runCommand":"graph run shortest-path"},"result":{"path":"A"}}""")]
    [Arguments("""{"schemaVersion":1,"command":"run shortest-path","path":{"A":1}}""")]
    public async Task A_malformed_payload_is_a_usage_error(string json)
    {
        var exception = Assert.Throws<Exception>(() => GraphCli.ResultOverlays.Parse(json, "bad.json"));

        await Assert.That(exception.GetType().Name).IsEqualTo("CliException");
        await Assert.That(exception.Message).Contains("'bad.json'");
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
