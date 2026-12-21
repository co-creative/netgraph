using System.Text.Json;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.UnitTests.Visualization;

public sealed class ViewModelOverlayTests
{
    private readonly record struct Road(string Source, string Target, double Km) : IEdge<string>;

    private sealed record Link(string Source, string Target) : IEdge<string>;

    [Test]
    public async Task A_page_without_overlays_has_no_overlay_data()
    {
        var data = GraphViewTests.Data(GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)])));

        await Assert.That(data.TryGetProperty("overlays", out _)).IsFalse();
    }

    [Test]
    public async Task Overlays_refer_to_vertex_and_edge_indices_and_add_edge_endpoints()
    {
        var graph = Graph.CreateDirected<string>([("A", "B"), ("B", "C"), ("C", "D")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("mine", GraphOverlayKind.Highlight, ["A"], [graph.Edges[2]])],
        };

        var overlay = await Single(GraphView.ToHtml(graph, options));

        await Assert.That(overlay.GetProperty("name").GetString()).IsEqualTo("mine");
        await Assert.That(overlay.GetProperty("kind").GetString()).IsEqualTo("highlight");
        await Assert.That(Ints(overlay.GetProperty("vertices"))).IsEquivalentTo([0, 2, 3], CollectionOrdering.Matching);
        await Assert.That(Ints(overlay.GetProperty("edges"))).IsEquivalentTo([2], CollectionOrdering.Matching);
        await Assert.That(overlay.TryGetProperty("groups", out _)).IsFalse();
        await Assert.That(overlay.TryGetProperty("verification", out _)).IsFalse();
    }

    [Test]
    public async Task Parallel_class_edges_stay_apart()
    {
        var graph = Graph.CreateDirected<string, Link>([new("a", "b"), new("a", "b")]);
        var options = new GraphViewOptions<string, Link>
        {
            Overlays = [new("second", GraphOverlayKind.Highlight, [], [graph.Edges[1]])],
        };

        await Assert.That(Ints((await Single(GraphView.ToHtml(graph, options))).GetProperty("edges"))).IsEquivalentTo([1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Equal_struct_edges_are_all_marked()
    {
        var graph = Graph.CreateDirected<string, Road>([new("a", "b", 1), new("a", "b", 1), new("a", "b", 2)]);
        var options = new GraphViewOptions<string, Road>
        {
            Overlays = [new("ones", GraphOverlayKind.Highlight, [], [new Road("a", "b", 1)])],
        };

        await Assert.That(Ints((await Single(GraphView.ToHtml(graph, options))).GetProperty("edges"))).IsEquivalentTo([0, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Paths_and_cycles_given_as_vertices_mark_the_edges_that_join_them()
    {
        var directed = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("b", "a")]);
        var cycle = await Single(GraphView.ToHtml(directed, new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [GraphOverlay.FromCycle<string, Edge<string>>("cycle", ["a", "b", "c"])],
        }));
        await Assert.That(Ints(cycle.GetProperty("edges"))).IsEquivalentTo([0, 1, 2], CollectionOrdering.Matching);

        var undirected = Graph.CreateUndirected<string>([("b", "a"), ("c", "b")]);
        var path = await Single(GraphView.ToHtml(undirected, new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("path", GraphOverlayKind.Path, ["a", "b", "c"], [])],
        }));
        await Assert.That(Ints(path.GetProperty("edges"))).IsEquivalentTo([0, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Groups_labels_and_verification_use_indices()
    {
        var graph = Graph.CreateUndirected<string>([("A", "B"), ("B", "C")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays =
            [
                new("check", GraphOverlayKind.Partition, [], [])
                {
                    Groups = [["A"], ["B", "C"]],
                    VertexLabels = new Dictionary<string, string> { ["C"] = "far" },
                    Verification = new(
                        CertificateClaim.Optimal,
                        [new GraphOverlayViolation<string, Edge<string>>("B and C clash", ["B"], [graph.Edges[1]])]),
                },
            ],
        };

        var overlay = await Single(GraphView.ToHtml(graph, options));

        await Assert.That(overlay.GetProperty("kind").GetString()).IsEqualTo("partition");
        await SequenceAssert.AreEqual<int>([[0], [1, 2]], overlay.GetProperty("groups").EnumerateArray().Select(Ints));
        await Assert.That(Ints(overlay.GetProperty("labelVertices"))).IsEquivalentTo([2], CollectionOrdering.Matching);
        await Assert.That(overlay.GetProperty("labelTexts").EnumerateArray().Select(text => text.GetString()!)).IsEquivalentTo(["far"], CollectionOrdering.Matching);
        var verification = overlay.GetProperty("verification");
        await Assert.That(verification.GetProperty("valid").GetBoolean()).IsFalse();
        await Assert.That(verification.GetProperty("claim").GetString()).IsEqualTo("optimal");
        var violation = verification.GetProperty("violations")[0];
        await Assert.That(violation.GetProperty("message").GetString()).IsEqualTo("B and C clash");
        await Assert.That(Ints(violation.GetProperty("vertices"))).IsEquivalentTo([1], CollectionOrdering.Matching);
        await Assert.That(Ints(violation.GetProperty("edges"))).IsEquivalentTo([1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task The_live_page_carries_the_overlays_too()
    {
        var graph = Graph.CreateDirected<string>([("A", "B")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("mine", GraphOverlayKind.Highlight, ["B"], [])],
        };

        var model = ViewModelBuilder.Build(ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: true, options), options, live: true);

        await Assert.That(model.Routes.Live).IsTrue();
        await Assert.That((await Assert.That(model.Overlays!).HasSingleItem()).Name).IsEqualTo("mine");
    }

    private static async Task<JsonElement> Single(string html) =>
        await Assert.That(GraphViewTests.Data(html).GetProperty("overlays").EnumerateArray()).HasSingleItem();

    private static int[] Ints(JsonElement array) => [.. array.EnumerateArray().Select(item => item.GetInt32())];
}
