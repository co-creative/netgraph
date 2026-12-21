using System.Text.Json;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.UnitTests.Visualization;

public sealed class GraphViewTests
{
    private readonly record struct Road(string Source, string Target, double Km) : IEdge<string>;

    private static readonly Road[] RouteMap =
    [
        new("A", "B", 2), new("A", "C", 6), new("B", "C", 2), new("B", "D", 2), new("C", "D", 2),
        new("C", "E", 4), new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
    ];

    [Test]
    public async Task Page_is_self_contained()
    {
        var html = GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)]));

        await Assert.That(html).StartsWith("<!DOCTYPE html>");
        await Assert.That(html).DoesNotContain("http://");
        await Assert.That(html).DoesNotContain("https://");
        await Assert.That(html).DoesNotContain("/*GRAPH_DATA*/");
        await Assert.That(html).DoesNotContain("<!--GRAPH_TITLE-->");
    }

    [Test]
    public async Task Hostile_labels_and_titles_cannot_break_out_of_the_page()
    {
        const string evil = "</script><script>alert(1)</script><!--";
        var graph = Graph.CreateDirected<string>([(evil, "ok")]);

        var html = GraphView.ToHtml(graph, new GraphViewOptions<string, Edge<string>> { Title = evil });

        await Assert.That(html).DoesNotContain("<script>alert(1)");
        await Assert.That(CountOccurrences(html, "</script>")).IsEqualTo(2);
        await Assert.That(html).Contains("&lt;/script&gt;");
        await Assert.That(Data(html).GetProperty("labels").EnumerateArray().Select(l => l.GetString())).Contains(evil);
    }

    [Test]
    public async Task Routes_follow_the_library_shortest_paths()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);

        var data = Data(GraphView.ToHtml(graph, new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km }));

        var labels = Labels(data);
        var (parents, distances) = await Routes(data, labels.Length);
        int a = Array.IndexOf(labels, "A"), f = Array.IndexOf(labels, "F");
        await Assert.That(distances[(a * labels.Length) + f]).IsEqualTo(6f);

        var expected = graph.ShortestPath("A", "F", road => road.Km)!;
        var walked = new List<string> { "F" };
        for (var v = f; v != a;)
        {
            var edge = RouteMap[parents[(a * labels.Length) + v]];
            v = Array.IndexOf(labels, edge.Source);
            walked.Insert(0, labels[v]);
        }

        await Assert.That(walked).IsEquivalentTo(expected.Vertices, CollectionOrdering.Matching);
        await Assert.That(float.IsNaN(distances[(f * labels.Length) + a])).IsTrue();
    }

    [Test]
    public async Task Analyses_come_from_the_library()
    {
        var dag = Graph.CreateDirected<string>([("web", "api"), ("web", "auth"), ("api", "domain"), ("auth", "domain"), ("domain", "db")]);

        var analysis = Data(GraphView.ToHtml(dag)).GetProperty("analysis");

        await Assert.That(analysis.GetProperty("layers").EnumerateArray().Select(l => l.GetInt32())).IsEquivalentTo([0, 1, 1, 2, 3], CollectionOrdering.Matching);
        await Assert.That(analysis.GetProperty("componentCount").GetInt32()).IsEqualTo(1);
        await Assert.That(analysis.GetProperty("spanningTree").GetArrayLength()).IsEqualTo(4);

        var cyclic = Graph.CreateDirected<int>([(1, 2), (2, 1), (3, 4)]);
        var cyclicAnalysis = Data(GraphView.ToHtml(cyclic)).GetProperty("analysis");
        await Assert.That(cyclicAnalysis.TryGetProperty("layers", out _)).IsFalse();
        await Assert.That(cyclicAnalysis.GetProperty("componentCount").GetInt32()).IsEqualTo(2);
        var strong = cyclicAnalysis.GetProperty("strong").EnumerateArray().Select(s => s.GetInt32()).ToArray();
        await Assert.That(strong[1]).IsEqualTo(strong[0]);
        await Assert.That(strong[3]).IsNotEqualTo(strong[2]);
    }

    [Test]
    public async Task Weak_points_refer_to_vertex_and_edge_indices()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("c", "d")]);

        var analysis = Data(GraphView.ToHtml(graph)).GetProperty("analysis");

        await Assert.That(analysis.GetProperty("cutVertices").EnumerateArray().Select(v => v.GetInt32())).IsEquivalentTo([2], CollectionOrdering.Matching);
        await Assert.That(analysis.GetProperty("bridges").EnumerateArray().Select(e => e.GetInt32())).IsEquivalentTo([3], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Routes_are_skipped_above_the_limit()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 4)]);

        var routes = Data(GraphView.ToHtml(graph, new GraphViewOptions<int, Edge<int>> { RouteVertexLimit = 3 })).GetProperty("routes");

        await Assert.That(routes.GetProperty("available").GetBoolean()).IsFalse();
        await Assert.That(routes.GetProperty("reason").GetString()).Contains("up to 3 vertices");
    }

    [Test]
    public async Task Negative_weights_use_Bellman_Ford_and_negative_cycles_disable_routes()
    {
        var negative = Graph.CreateDirected<string, Road>([new("a", "b", 4), new("a", "c", 1), new("c", "b", -2)]);
        var data = Data(GraphView.ToHtml(negative, new GraphViewOptions<string, Road> { EdgeWeight = r => r.Km }));
        var labels = Labels(data);
        var (_, distances) = await Routes(data, labels.Length);
        await Assert.That(distances[(Array.IndexOf(labels, "a") * labels.Length) + Array.IndexOf(labels, "b")]).IsEqualTo(-1f);

        var cycle = Graph.CreateDirected<string, Road>([new("a", "b", 1), new("b", "a", -3)]);
        var routes = Data(GraphView.ToHtml(cycle, new GraphViewOptions<string, Road> { EdgeWeight = r => r.Km })).GetProperty("routes");
        await Assert.That(routes.GetProperty("available").GetBoolean()).IsFalse();
    }

    [Test]
    public async Task Self_loops_turn_off_coloring_but_keep_the_other_analyses()
    {
        var graph = Graph.CreateUndirected<string>([("a", "a"), ("a", "b"), ("b", "c")]);

        var analysis = Data(GraphView.ToHtml(graph)).GetProperty("analysis");

        await Assert.That(analysis.TryGetProperty("colors", out _)).IsFalse();
        await Assert.That(analysis.GetProperty("componentCount").GetInt32()).IsEqualTo(1);
        await Assert.That(analysis.GetProperty("bridges").GetArrayLength()).IsEqualTo(2);
    }

    [Test]
    public async Task Communities_group_densely_connected_vertices()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("a", "c"), ("c", "d"), ("d", "e"), ("e", "f"), ("d", "f")]);

        var analysis = Data(GraphView.ToHtml(graph)).GetProperty("analysis");

        await Assert.That(analysis.GetProperty("communityCount").GetInt32()).IsEqualTo(2);
        await Assert.That(analysis.GetProperty("modularity").GetDouble()).IsEqualTo(5d / 14d).Within(1e-12);
        int[] communities = [.. analysis.GetProperty("communities").EnumerateArray().Select(value => value.GetInt32())];
        await Assert.That(communities).IsEquivalentTo([0, 0, 0, 1, 1, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Communities_ignore_weights_when_one_is_negative()
    {
        var graph = Graph.CreateDirected<string, Road>([new("a", "b", 1), new("b", "c", -1)]);

        var analysis = Data(GraphView.ToHtml(graph, new GraphViewOptions<string, Road> { EdgeWeight = r => r.Km })).GetProperty("analysis");

        await Assert.That(analysis.GetProperty("communityCount").GetInt32()).IsEqualTo(1);
    }

    [Test]
    public void Non_finite_weights_are_rejected()
    {
        var graph = Graph.CreateDirected<string, Road>([new("a", "b", double.NaN)]);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GraphView.ToHtml(graph, new GraphViewOptions<string, Road> { EdgeWeight = r => r.Km }));
    }

    [Test]
    public async Task Automatic_renderer_switches_to_WebGL_at_the_threshold()
    {
        var threshold = GraphViewOptions<int, Edge<int>>.WebGLThreshold;
        // A path of k vertices has k - 1 edges: 2k - 1 elements.
        var below = PathGraph(threshold / 2);
        var at = PathGraph((threshold / 2) + 1);

        await Assert.That(Data(GraphView.ToHtml(below)).GetProperty("renderer").GetString()).IsEqualTo("canvas");
        await Assert.That(Data(GraphView.ToHtml(at)).GetProperty("renderer").GetString()).IsEqualTo("webgl");
        await Assert.That(GraphView.ToHtml(at)).Contains("getContext(\"webgl2\"");
    }

    [Test]
    public async Task Renderer_option_overrides_the_size()
    {
        var small = Graph.CreateDirected<int>([(1, 2)]);
        var large = PathGraph(GraphViewOptions<int, Edge<int>>.WebGLThreshold);

        await Assert.That(Data(GraphView.ToHtml(small, new GraphViewOptions<int, Edge<int>> { Renderer = GraphViewRenderer.WebGL })).GetProperty("renderer").GetString()).IsEqualTo("webgl");
        await Assert.That(Data(GraphView.ToHtml(large, new GraphViewOptions<int, Edge<int>> { Renderer = GraphViewRenderer.Canvas })).GetProperty("renderer").GetString()).IsEqualTo("canvas");
    }

    [Test]
    public void Options_are_validated()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GraphView.ToHtml(graph, new GraphViewOptions<int, Edge<int>> { Renderer = (GraphViewRenderer)7 }));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GraphView.ToHtml(graph, new GraphViewOptions<int, Edge<int>> { RouteVertexLimit = -1 }));
    }

    [Test]
    public async Task Save_writes_the_page()
    {
        var path = Path.Combine(Path.GetTempPath(), $"graph-view-{Guid.NewGuid():N}.html");
        try
        {
            GraphView.Save(Graph.CreateUndirected<int>([(1, 2)]), path);
            await Assert.That(File.ReadAllText(path)).StartsWith("<!DOCTYPE html>");
        }
        finally
        {
            File.Delete(path);
        }
    }

    internal static JsonElement Data(string html)
    {
        const string open = "<script id=\"graph-data\" type=\"application/json\">";
        var start = html.IndexOf(open, StringComparison.Ordinal) + open.Length;
        var end = html.IndexOf("</script>", start, StringComparison.Ordinal);
        return JsonDocument.Parse(html[start..end]).RootElement.Clone();
    }

    private static IReadOnlyDirectedGraph<int, Edge<int>> PathGraph(int vertices) =>
        Graph.CreateDirected<int>([.. Enumerable.Range(0, vertices - 1).Select(i => (i, i + 1))]);

    private static string[] Labels(JsonElement data) => [.. data.GetProperty("labels").EnumerateArray().Select(l => l.GetString()!)];

    private static async Task<(int[] Parents, float[] Distances)> Routes(JsonElement data, int n)
    {
        var routes = data.GetProperty("routes");
        await Assert.That(routes.GetProperty("available").GetBoolean()).IsTrue();
        var parents = Convert.FromBase64String(routes.GetProperty("parents").GetString()!);
        var distances = Convert.FromBase64String(routes.GetProperty("distances").GetString()!);
        await Assert.That(parents.Length).IsEqualTo(n * n * 4);
        return (
            [.. Enumerable.Range(0, n * n).Select(i => BitConverter.ToInt32(parents, i * 4))],
            [.. Enumerable.Range(0, n * n).Select(i => BitConverter.ToSingle(distances, i * 4))]);
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + 1, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
