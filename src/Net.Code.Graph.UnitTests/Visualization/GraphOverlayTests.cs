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

    [Test]
    public async Task Overlay_copies_what_it_marks()
    {
        List<string> vertices = ["a", "b"];
        var overlay = new GraphOverlay<string, Edge<string>>("mine", GraphOverlayKind.Highlight, vertices, []);

        vertices.Add("c");

        await Assert.That(overlay.Name).IsEqualTo("mine");
        await Assert.That(overlay.Kind).IsEqualTo(GraphOverlayKind.Highlight);
        await Assert.That(overlay.Vertices).IsEquivalentTo(["a", "b"], CollectionOrdering.Matching);
        await Assert.That(overlay.Edges).IsEmpty();
        await Assert.That(overlay.Groups).IsEmpty();
        await Assert.That(overlay.VertexLabels).IsEmpty();
        await Assert.That(overlay.Verification).IsNull();
    }

    [Test]
    public void Overlay_arguments_are_validated()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new GraphOverlay<int, Edge<int>>(" ", GraphOverlayKind.Path, [], []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new GraphOverlay<int, Edge<int>>(null!, GraphOverlayKind.Path, [], []));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new GraphOverlay<int, Edge<int>>("x", (GraphOverlayKind)42, [], []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new GraphOverlay<int, Edge<int>>("x", GraphOverlayKind.Path, null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new GraphOverlay<int, Edge<int>>("x", GraphOverlayKind.Path, [], null!));
    }

    [Test]
    public async Task Duplicate_overlay_names_are_rejected_by_the_page()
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

        var exception = Assert.ThrowsExactly<ArgumentException>(() => GraphView.ToHtml(graph, options));

        await Assert.That(exception.Message).Contains("'same'");
    }

    [Test]
    public async Task Unknown_vertex_names_the_overlay_and_the_vertex()
    {
        var graph = Graph.CreateDirected<string>([("A", "B")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("path", GraphOverlayKind.Path, ["A", "Z"], [])],
        };

        var exception = Assert.ThrowsExactly<ArgumentException>(() => GraphView.ToHtml(graph, options));

        await Assert.That(exception.Message).Contains("'path'");
        await Assert.That(exception.Message).Contains("'Z'");
    }

    [Test]
    public void Unknown_edge_is_rejected_by_the_page_and_the_live_server()
    {
        var graph = Graph.CreateDirected<string>([("A", "B")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("cut", GraphOverlayKind.Cut, [], [new Edge<string>("B", "A")])],
        };

        Assert.ThrowsExactly<ArgumentException>(() => GraphView.ToHtml(graph, options));
        Assert.ThrowsExactly<ArgumentException>(() => GraphViewServer.Start(graph, options));
    }

    [Test]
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
            Assert.ThrowsExactly<ArgumentException>(() => GraphView.ToHtml(graph, new GraphViewOptions<string, Edge<string>> { Overlays = [overlay] }));
        }
    }

    [Test]
    public async Task FromPath_marks_the_path_and_labels_the_cost_at_each_vertex()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var path = graph.ShortestPath("A", "F", road => road.Km)!;

        var overlay = GraphOverlay.FromPath("route", path, road => road.Km);

        await Assert.That(overlay.Kind).IsEqualTo(GraphOverlayKind.Path);
        await Assert.That(overlay.Vertices).IsEquivalentTo(path.Vertices, CollectionOrdering.Matching);
        await Assert.That(overlay.Edges).IsEquivalentTo(path.Edges, CollectionOrdering.Matching);
        await Assert.That(overlay.VertexLabels["A"]).IsEqualTo("0");
        await Assert.That(overlay.VertexLabels["F"]).IsEqualTo("6");
        await Assert.That(overlay.VertexLabels.Count).IsEqualTo(path.Vertices.Count);
    }

    [Test]
    public async Task FromPath_without_edge_costs_labels_the_source_and_the_target()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var path = graph.ShortestPath("A", "F", road => road.Km)!;

        var overlay = GraphOverlay.FromPath("route", path);

        await Assert.That(overlay.VertexLabels.Count).IsEqualTo(2);
        await Assert.That(overlay.VertexLabels["A"]).IsEqualTo("0");
        await Assert.That(overlay.VertexLabels["F"]).IsEqualTo("6");
    }

    [Test]
    public async Task FromCycle_takes_vertices_or_edges_in_order()
    {
        var byVertices = GraphOverlay.FromCycle<string, Edge<string>>("cycle", ["a", "b", "c"]);
        var edges = new[] { new Edge<string>("a", "b"), new Edge<string>("b", "a") };
        var byEdges = GraphOverlay.FromCycle<string, Edge<string>>("cycle", edges);

        await Assert.That(byVertices.Kind).IsEqualTo(GraphOverlayKind.Cycle);
        await Assert.That(byVertices.Vertices).IsEquivalentTo(["a", "b", "c"], CollectionOrdering.Matching);
        await Assert.That(byVertices.Edges).IsEmpty();
        await Assert.That(byEdges.Vertices).IsEquivalentTo(["a", "b"], CollectionOrdering.Matching);
        await Assert.That(byEdges.Edges).IsEquivalentTo(edges, CollectionOrdering.Matching);
    }

    [Test]
    public async Task FromMaxFlow_shows_the_min_cut_and_its_two_sides()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var result = graph.EdmondsKarpMaxFlow("A", "F", road => road.Km);

        var overlay = GraphOverlay.FromMaxFlow("cut", result);

        await Assert.That(overlay.Kind).IsEqualTo(GraphOverlayKind.Cut);
        await Assert.That(overlay.Edges).IsEquivalentTo(result.MinCutEdges, CollectionOrdering.Matching);
        await Assert.That(overlay.Groups.Count).IsEqualTo(2);
        await Assert.That(overlay.Groups[0].Order()).IsEquivalentTo(result.SourcePartition.Order(), CollectionOrdering.Matching);
        await Assert.That(overlay.Groups[1].Order()).IsEquivalentTo(result.SinkPartition.Order(), CollectionOrdering.Matching);
    }

    [Test]
    public async Task FromPartition_FromSpanningForest_and_FromVerification()
    {
        var graph = Graph.CreateUndirected<string, Road>(RouteMap);

        var partition = GraphOverlay.FromPartition<string, Road>("sides", [["A", "B"], ["C"]]);
        await Assert.That(partition.Kind).IsEqualTo(GraphOverlayKind.Partition);
        await Assert.That(partition.Vertices).IsEquivalentTo(["A", "B", "C"], CollectionOrdering.Matching);
        await Assert.That(partition.Groups.Count).IsEqualTo(2);

        var forest = graph.KruskalMinimumSpanningForest(road => road.Km);
        var tree = GraphOverlay.FromSpanningForest("tree", forest);
        await Assert.That(tree.Kind).IsEqualTo(GraphOverlayKind.Highlight);
        await Assert.That(tree.Edges).IsEquivalentTo(forest.Edges, CollectionOrdering.Matching);

        // The forest no longer fits a graph in which one of its edges is heavier.
        var heavier = Graph.CreateUndirected<string, Road>([.. RouteMap.Select(road => road with { Km = road.Km + (road == forest.Edges[0] ? 100 : 0) })]);
        var verification = forest.Verify(heavier, road => road.Km);
        await Assert.That(verification.IsValid).IsFalse();

        var failed = GraphOverlay.FromVerification("check", verification);
        await Assert.That(failed.Kind).IsEqualTo(GraphOverlayKind.Highlight);
        await Assert.That(failed.Verification!.IsValid).IsFalse();
        await Assert.That(failed.Verification.Violations.Count).IsEqualTo(verification.Violations.Count);
        await Assert.That(failed.Edges).IsEquivalentTo(verification.Violations.SelectMany(violation => violation.Edges), CollectionOrdering.Matching);
        await Assert.That(failed.Verification.Violations[0].Message).IsEqualTo(verification.Violations[0].Message);
    }

    [Test]
    public async Task Overlay_verification_wraps_a_library_result()
    {
        var dag = Graph.CreateDirected<string>([("a", "b")]);
        var result = dag.TopologicalSort().Verify(dag);

        var verification = GraphOverlayVerification<string, Edge<string>>.From(result);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Optimal);
        await Assert.That(verification.Violations).IsEmpty();
    }
}
