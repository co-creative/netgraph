using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.UnitTests.Visualization;

public sealed class GraphOverlayTests
{
    private readonly record struct Road(string Source, string Target, double Km) : IEdge<string>;

    private static readonly Road[] RouteMap =
    [
        new("A", "B", 2), new("A", "C", 6), new("B", "C", 2), new("B", "D", 2), new("C", "D", 2),
        new("C", "E", 4), new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
    ];

    [Fact]
    public void Overlay_copies_what_it_marks()
    {
        List<string> vertices = ["a", "b"];
        var overlay = new GraphOverlay<string, Edge<string>>("mine", GraphOverlayKind.Highlight, vertices, []);

        vertices.Add("c");

        Assert.Equal("mine", overlay.Name);
        Assert.Equal(GraphOverlayKind.Highlight, overlay.Kind);
        Assert.Equal(["a", "b"], overlay.Vertices);
        Assert.Empty(overlay.Edges);
        Assert.Empty(overlay.Groups);
        Assert.Empty(overlay.VertexLabels);
        Assert.Null(overlay.Verification);
    }

    [Fact]
    public void Overlay_arguments_are_validated()
    {
        Assert.Throws<ArgumentException>(() => new GraphOverlay<int, Edge<int>>(" ", GraphOverlayKind.Path, [], []));
        Assert.Throws<ArgumentNullException>(() => new GraphOverlay<int, Edge<int>>(null!, GraphOverlayKind.Path, [], []));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GraphOverlay<int, Edge<int>>("x", (GraphOverlayKind)42, [], []));
        Assert.Throws<ArgumentNullException>(() => new GraphOverlay<int, Edge<int>>("x", GraphOverlayKind.Path, null!, []));
        Assert.Throws<ArgumentNullException>(() => new GraphOverlay<int, Edge<int>>("x", GraphOverlayKind.Path, [], null!));
    }

    [Fact]
    public void Duplicate_overlay_names_are_rejected_by_the_page()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);
        var options = new GraphViewOptions<int, Edge<int>>
        {
            Overlays =
            [
                new("same", GraphOverlayKind.Highlight, [1], []),
                new("same", GraphOverlayKind.Highlight, [2], []),
            ],
        };

        var exception = Assert.Throws<ArgumentException>(() => GraphView.ToHtml(graph, options));

        Assert.Contains("'same'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_vertex_names_the_overlay_and_the_vertex()
    {
        var graph = Graph.CreateDirected<string>([("A", "B")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("path", GraphOverlayKind.Path, ["A", "Z"], [])],
        };

        var exception = Assert.Throws<ArgumentException>(() => GraphView.ToHtml(graph, options));

        Assert.Contains("'path'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'Z'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_edge_is_rejected_by_the_page_and_the_live_server()
    {
        var graph = Graph.CreateDirected<string>([("A", "B")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("cut", GraphOverlayKind.Cut, [], [new Edge<string>("B", "A")])],
        };

        Assert.Throws<ArgumentException>(() => GraphView.ToHtml(graph, options));
        Assert.Throws<ArgumentException>(() => GraphViewServer.Start(graph, options));
    }

    [Fact]
    public void Unknown_vertices_in_groups_labels_and_violations_are_rejected()
    {
        var graph = Graph.CreateUndirected<string>([("A", "B")]);
        GraphOverlay<string, Edge<string>>[] overlays =
        [
            new("g", GraphOverlayKind.Partition, [], []) { Groups = [["A"], ["Q"]] },
            new("l", GraphOverlayKind.Highlight, ["A"], []) { VertexLabels = new Dictionary<string, string> { ["Q"] = "1" } },
            new("v", GraphOverlayKind.Highlight, [], [])
            {
                Verification = new(CertificateClaim.Optimal, [new GraphOverlayViolation<string, Edge<string>>("bad", ["Q"], [])]),
            },
        ];

        foreach (var overlay in overlays)
        {
            Assert.Throws<ArgumentException>(() => GraphView.ToHtml(graph, new GraphViewOptions<string, Edge<string>> { Overlays = [overlay] }));
        }
    }

    [Fact]
    public void FromPath_marks_the_path_and_labels_the_cost_at_each_vertex()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var path = graph.ShortestPath("A", "F", road => road.Km)!;

        var overlay = GraphOverlay.FromPath("route", path, road => road.Km);

        Assert.Equal(GraphOverlayKind.Path, overlay.Kind);
        Assert.Equal(path.Vertices, overlay.Vertices);
        Assert.Equal(path.Edges, overlay.Edges);
        Assert.Equal("0", overlay.VertexLabels["A"]);
        Assert.Equal("6", overlay.VertexLabels["F"]);
        Assert.Equal(path.Vertices.Count, overlay.VertexLabels.Count);
    }

    [Fact]
    public void FromPath_without_edge_costs_labels_the_source_and_the_target()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var path = graph.ShortestPath("A", "F", road => road.Km)!;

        var overlay = GraphOverlay.FromPath("route", path);

        Assert.Equal(2, overlay.VertexLabels.Count);
        Assert.Equal("0", overlay.VertexLabels["A"]);
        Assert.Equal("6", overlay.VertexLabels["F"]);
    }

    [Fact]
    public void FromCycle_takes_vertices_or_edges_in_order()
    {
        var byVertices = GraphOverlay.FromCycle<string, Edge<string>>("cycle", ["a", "b", "c"]);
        var edges = new[] { new Edge<string>("a", "b"), new Edge<string>("b", "a") };
        var byEdges = GraphOverlay.FromCycle<string, Edge<string>>("cycle", edges);

        Assert.Equal(GraphOverlayKind.Cycle, byVertices.Kind);
        Assert.Equal(["a", "b", "c"], byVertices.Vertices);
        Assert.Empty(byVertices.Edges);
        Assert.Equal(["a", "b"], byEdges.Vertices);
        Assert.Equal(edges, byEdges.Edges);
    }

    [Fact]
    public void FromMaxFlow_shows_the_min_cut_and_its_two_sides()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var result = graph.EdmondsKarpMaxFlow("A", "F", road => road.Km);

        var overlay = GraphOverlay.FromMaxFlow("cut", result);

        Assert.Equal(GraphOverlayKind.Cut, overlay.Kind);
        Assert.Equal(result.MinCutEdges, overlay.Edges);
        Assert.Equal(2, overlay.Groups.Count);
        Assert.Equal(result.SourcePartition.Order(), overlay.Groups[0].Order());
        Assert.Equal(result.SinkPartition.Order(), overlay.Groups[1].Order());
    }

    [Fact]
    public void FromPartition_FromSpanningForest_and_FromVerification()
    {
        var graph = Graph.CreateUndirected<string, Road>(RouteMap);

        var partition = GraphOverlay.FromPartition<string, Road>("sides", [["A", "B"], ["C"]]);
        Assert.Equal(GraphOverlayKind.Partition, partition.Kind);
        Assert.Equal(["A", "B", "C"], partition.Vertices);
        Assert.Equal(2, partition.Groups.Count);

        var forest = graph.KruskalMinimumSpanningForest(road => road.Km);
        var tree = GraphOverlay.FromSpanningForest("tree", forest);
        Assert.Equal(GraphOverlayKind.Highlight, tree.Kind);
        Assert.Equal(forest.Edges, tree.Edges);

        // The forest no longer fits a graph in which one of its edges is heavier.
        var heavier = Graph.CreateUndirected<string, Road>([.. RouteMap.Select(road => road with { Km = road.Km + (road == forest.Edges[0] ? 100 : 0) })]);
        var verification = forest.Verify(heavier, road => road.Km);
        Assert.False(verification.IsValid);

        var failed = GraphOverlay.FromVerification("check", verification);
        Assert.Equal(GraphOverlayKind.Highlight, failed.Kind);
        Assert.False(failed.Verification!.IsValid);
        Assert.Equal(verification.Violations.Count, failed.Verification.Violations.Count);
        Assert.Equal(verification.Violations.SelectMany(violation => violation.Edges).Distinct(), failed.Edges);
        Assert.Equal(verification.Violations[0].Message, failed.Verification.Violations[0].Message);
    }

    [Fact]
    public void Overlay_verification_wraps_a_library_result()
    {
        var dag = Graph.CreateDirected<string>([("a", "b")]);
        var result = dag.TopologicalSort().Verify(dag);

        var verification = GraphOverlayVerification<string, Edge<string>>.From(result);

        Assert.True(verification.IsValid);
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
        Assert.Empty(verification.Violations);
    }
}
