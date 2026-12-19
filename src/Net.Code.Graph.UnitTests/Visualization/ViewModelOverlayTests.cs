using System.Text.Json;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.UnitTests.Visualization;

public sealed class ViewModelOverlayTests
{
    private readonly record struct Road(string Source, string Target, double Km) : IEdge<string>;

    private sealed record Link(string Source, string Target) : IEdge<string>;

    [Fact]
    public void A_page_without_overlays_has_no_overlay_data()
    {
        var data = GraphViewTests.Data(GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)])));

        Assert.False(data.TryGetProperty("overlays", out _));
    }

    [Fact]
    public void Overlays_refer_to_vertex_and_edge_indices_and_add_edge_endpoints()
    {
        var graph = Graph.CreateDirected<string>([("A", "B"), ("B", "C"), ("C", "D")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("mine", GraphOverlayKind.Highlight, ["A"], [graph.Edges[2]])],
        };

        var overlay = Single(GraphView.ToHtml(graph, options));

        Assert.Equal("mine", overlay.GetProperty("name").GetString());
        Assert.Equal("highlight", overlay.GetProperty("kind").GetString());
        Assert.Equal([0, 2, 3], Ints(overlay.GetProperty("vertices")));
        Assert.Equal([2], Ints(overlay.GetProperty("edges")));
        Assert.False(overlay.TryGetProperty("groups", out _));
        Assert.False(overlay.TryGetProperty("verification", out _));
    }

    [Fact]
    public void Parallel_class_edges_stay_apart()
    {
        var graph = Graph.CreateDirected<string, Link>([new("a", "b"), new("a", "b")]);
        var options = new GraphViewOptions<string, Link>
        {
            Overlays = [new("second", GraphOverlayKind.Highlight, [], [graph.Edges[1]])],
        };

        Assert.Equal([1], Ints(Single(GraphView.ToHtml(graph, options)).GetProperty("edges")));
    }

    [Fact]
    public void Equal_struct_edges_are_all_marked()
    {
        var graph = Graph.CreateDirected<string, Road>([new("a", "b", 1), new("a", "b", 1), new("a", "b", 2)]);
        var options = new GraphViewOptions<string, Road>
        {
            Overlays = [new("ones", GraphOverlayKind.Highlight, [], [new Road("a", "b", 1)])],
        };

        Assert.Equal([0, 1], Ints(Single(GraphView.ToHtml(graph, options)).GetProperty("edges")));
    }

    [Fact]
    public void Paths_and_cycles_given_as_vertices_mark_the_edges_that_join_them()
    {
        var directed = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("b", "a")]);
        var cycle = Single(GraphView.ToHtml(directed, new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [GraphOverlay.FromCycle<string, Edge<string>>("cycle", ["a", "b", "c"])],
        }));
        Assert.Equal([0, 1, 2], Ints(cycle.GetProperty("edges")));

        var undirected = Graph.CreateUndirected<string>([("b", "a"), ("c", "b")]);
        var path = Single(GraphView.ToHtml(undirected, new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("path", GraphOverlayKind.Path, ["a", "b", "c"], [])],
        }));
        Assert.Equal([0, 1], Ints(path.GetProperty("edges")));
    }

    [Fact]
    public void Groups_labels_and_verification_use_indices()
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

        var overlay = Single(GraphView.ToHtml(graph, options));

        Assert.Equal("partition", overlay.GetProperty("kind").GetString());
        Assert.Equal([[0], [1, 2]], overlay.GetProperty("groups").EnumerateArray().Select(Ints));
        Assert.Equal([2], Ints(overlay.GetProperty("labelVertices")));
        Assert.Equal(["far"], overlay.GetProperty("labelTexts").EnumerateArray().Select(text => text.GetString()));
        var verification = overlay.GetProperty("verification");
        Assert.False(verification.GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", verification.GetProperty("claim").GetString());
        var violation = verification.GetProperty("violations")[0];
        Assert.Equal("B and C clash", violation.GetProperty("message").GetString());
        Assert.Equal([1], Ints(violation.GetProperty("vertices")));
        Assert.Equal([1], Ints(violation.GetProperty("edges")));
    }

    [Fact]
    public void The_live_page_carries_the_overlays_too()
    {
        var graph = Graph.CreateDirected<string>([("A", "B")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays = [new("mine", GraphOverlayKind.Highlight, ["B"], [])],
        };

        var model = ViewModelBuilder.Build(ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: true, options), options, live: true);

        Assert.True(model.Routes.Live);
        Assert.Equal("mine", Assert.Single(model.Overlays!).Name);
    }

    private static JsonElement Single(string html) =>
        Assert.Single(GraphViewTests.Data(html).GetProperty("overlays").EnumerateArray());

    private static int[] Ints(JsonElement array) => [.. array.EnumerateArray().Select(item => item.GetInt32())];
}
