using System.Net;
using System.Text;
using System.Text.Json;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.UnitTests.Visualization;

public sealed class GraphViewServerTests
{
    private const string Token = "0123456789abcdef0123456789abcdef";
    private const string Host = "127.0.0.1:5000";

    private readonly record struct Road(string Source, string Target, double Km) : IEdge<string>;

    private static readonly Road[] RouteMap =
    [
        new("A", "B", 2), new("A", "C", 6), new("B", "C", 2), new("B", "D", 2), new("C", "D", 2),
        new("C", "E", 4), new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
    ];

    [Test]
    public async Task Live_trees_match_the_precomputed_routes_of_the_static_page()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };
        var data = GraphViewTests.Data(GraphView.ToHtml(graph, options));
        var routes = data.GetProperty("routes");
        var staticParents = Ints(routes.GetProperty("parents").GetString()!);
        var staticDistances = Floats(routes.GetProperty("distances").GetString()!);
        var source = Source(graph, options);
        var n = source.VertexCount;

        for (var s = 0; s < n; s++)
        {
            var (parents, distances) = await Decode(source.TreeFrom(s));
            await Assert.That(distances).IsEquivalentTo(staticDistances.AsSpan(s * n, n).ToArray(), CollectionOrdering.Matching);
            await Assert.That(parents).IsEquivalentTo(staticParents.AsSpan(s * n, n).ToArray(), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Live_tree_follows_the_library_route()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };
        var labels = Labels(graph, options);
        var (parents, distances) = await Decode(Source(graph, options).TreeFrom(Array.IndexOf(labels, "A")));

        var f = Array.IndexOf(labels, "F");
        await Assert.That(distances[f]).IsEqualTo(6f);
        await Assert.That(Walk(RouteMap, labels, parents, "A", "F")).IsEquivalentTo(graph.ShortestPath("A", "F", road => road.Km)!.Vertices, CollectionOrdering.Matching);
        await Assert.That(float.IsNaN((await Decode(Source(graph, options).TreeFrom(f))).Distances[Array.IndexOf(labels, "A")])).IsTrue();
    }

    [Test]
    public async Task Zero_weight_cycles_do_not_create_parent_cycles()
    {
        Road[] roads = [new("a", "b", 0), new("b", "a", 0), new("b", "c", 0), new("c", "b", 0), new("c", "d", 1)];
        var graph = Graph.CreateDirected<string, Road>(roads);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };
        var labels = Labels(graph, options);

        var (parents, distances) = await Decode(Source(graph, options).TreeFrom(Array.IndexOf(labels, "a")));

        await Assert.That(distances[Array.IndexOf(labels, "d")]).IsEqualTo(1f);
        await Assert.That(Walk(roads, labels, parents, "a", "d")).IsEquivalentTo(["a", "b", "c", "d"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Negative_weights_use_Bellman_Ford_and_a_reachable_negative_cycle_is_reported_per_source()
    {
        Road[] roads = [new("a", "b", 4), new("a", "c", 1), new("c", "b", -2), new("x", "y", 1), new("y", "x", -3)];
        var graph = Graph.CreateDirected<string, Road>(roads);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };
        var labels = Labels(graph, options);
        var source = Source(graph, options);

        await Assert.That((await Decode(source.TreeFrom(Array.IndexOf(labels, "a")))).Distances[Array.IndexOf(labels, "b")]).IsEqualTo(-1f);
        var fromX = source.TreeFrom(Array.IndexOf(labels, "x"));
        await Assert.That(fromX.Available).IsFalse();
        await Assert.That(fromX.Reason).Contains("negative cycle");
    }

    [Test]
    public async Task Undirected_graphs_with_a_negative_weight_have_no_routes()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("a", "b", -1)]);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };

        var routes = GraphViewTests.Data(Page(graph, options)).GetProperty("routes");
        var tree = Source(graph, options).TreeFrom(0);

        await Assert.That(routes.GetProperty("available").GetBoolean()).IsFalse();
        await Assert.That(routes.GetProperty("live").GetBoolean()).IsTrue();
        await Assert.That(tree.Available).IsFalse();
        await Assert.That(tree.Reason).Contains("negative weight");
    }

    [Test]
    public async Task A_live_page_has_no_precomputed_routes_whatever_its_size()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3)]);

        var routes = GraphViewTests.Data(Page(graph, new GraphViewOptions<int, Edge<int>> { RouteVertexLimit = 1 })).GetProperty("routes");

        await Assert.That(routes.GetProperty("available").GetBoolean()).IsTrue();
        await Assert.That(routes.GetProperty("live").GetBoolean()).IsTrue();
        await Assert.That(routes.TryGetProperty("parents", out _)).IsFalse();
    }

    [Test]
    public async Task Handler_serves_the_page_under_the_token()
    {
        var response = Handler("<!DOCTYPE html>page").Handle(new("GET", $"/{Token}/", Host));

        await Assert.That(response.StatusCode).IsEqualTo(200);
        await Assert.That(response.ContentType).StartsWith("text/html");
        await Assert.That(Encoding.UTF8.GetString(response.Body)).IsEqualTo("<!DOCTYPE html>page");
    }

    [Test]
    public async Task Handler_redirects_the_token_without_a_trailing_slash()
    {
        var response = Handler().Handle(new("GET", $"/{Token}", Host));

        await Assert.That(response.StatusCode).IsEqualTo(308);
        await Assert.That(response.Location).IsEqualTo($"/{Token}/");
    }

    [Test]
    public async Task Handler_answers_a_tree_as_json()
    {
        var response = Handler().Handle(new("GET", $"/{Token}/tree?from=0", Host));

        await Assert.That(response.StatusCode).IsEqualTo(200);
        await Assert.That(response.ContentType).StartsWith("application/json");
        var json = JsonDocument.Parse(response.Body).RootElement;
        await Assert.That(json.GetProperty("available").GetBoolean()).IsTrue();
        await Assert.That(Convert.FromBase64String(json.GetProperty("parents").GetString()!).Length).IsEqualTo(3 * sizeof(int));
    }

    [Test]
    [Arguments("GET", "/", Host, 404)]
    [Arguments("GET", "/0123456789abcdef0123456789abcdee/", Host, 404)]
    [Arguments("GET", "/" + Token + "/other", Host, 404)]
    [Arguments("GET", "/" + Token + "/", "evil.example", 400)]
    [Arguments("GET", "/" + Token + "/", null, 400)]
    [Arguments("POST", "/" + Token + "/tree?from=0", Host, 405)]
    [Arguments("GET", "/" + Token + "/tree", Host, 400)]
    [Arguments("GET", "/" + Token + "/tree?from=x", Host, 400)]
    [Arguments("GET", "/" + Token + "/tree?from=-1", Host, 400)]
    [Arguments("GET", "/" + Token + "/tree?from=3", Host, 400)]
    public async Task Handler_refuses_everything_else(string method, string target, string? host, int status)
    {
        await Assert.That(Handler().Handle(new(method, target, host)).StatusCode).IsEqualTo(status);
    }

    [Test]
    public async Task Handler_answers_500_with_the_reason_when_a_tree_cannot_be_computed()
    {
        var handler = new GraphViewRequestHandler("<!DOCTYPE html>", Token, new FailingRouteSource(), Host);

        var response = handler.Handle(new("GET", $"/{Token}/tree?from=1", Host));

        await Assert.That(response.StatusCode).IsEqualTo(500);
        await Assert.That(response.ContentType).StartsWith("text/plain");
        await Assert.That(Encoding.UTF8.GetString(response.Body)).Contains("The route could not be computed: search failed");
    }

    private sealed class FailingRouteSource : IRouteSource
    {
        public int VertexCount => 3;

        public Routes TreeFrom(int source) => throw new InvalidOperationException("search failed");
    }

    [Test]
    public async Task Request_heads_are_parsed_strictly()
    {
        await Assert.That(GraphViewRequest.Parse("GET /x/tree?from=1 HTTP/1.1\r\nhost: 127.0.0.1:80\r\nAccept: */*")).IsEqualTo(new GraphViewRequest("GET", "/x/tree?from=1", "127.0.0.1:80"));
        await Assert.That(GraphViewRequest.Parse(string.Empty)).IsNull();
        await Assert.That(GraphViewRequest.Parse("GET x HTTP/1.1")).IsNull();
        await Assert.That(GraphViewRequest.Parse("GET /x SPDY/3")).IsNull();
        await Assert.That(GraphViewRequest.Parse("GET /x HTTP/1.1\r\nHost: a\r\nHost: b")).IsNull();
    }

    [Test]
    public async Task Server_listens_on_loopback_and_answers_routes_until_disposed()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        using var http = new HttpClient();
        Uri url;

        await using (var server = GraphViewServer.Start(graph))
        {
            url = server.Url;
            await Assert.That(url.Host).IsEqualTo("127.0.0.1");
            await Assert.That(url.AbsolutePath).EndsWith("/");

            var page = await http.GetStringAsync(url);
            await Assert.That(GraphViewTests.Data(page).GetProperty("routes").GetProperty("live").GetBoolean()).IsTrue();

            var tree = JsonDocument.Parse(await http.GetStringAsync(new Uri(url, "tree?from=0"))).RootElement;
            await Assert.That(tree.GetProperty("available").GetBoolean()).IsTrue();

            using var wrongToken = await http.GetAsync(new Uri(url, "/0000/"));
            await Assert.That(wrongToken.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        }

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => http.GetStringAsync(url));
    }

    [Test]
    public void Server_rejects_a_missing_graph()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GraphViewServer.Start((IReadOnlyDirectedGraph<int, Edge<int>>)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => GraphViewServer.Start((IReadOnlyUndirectedGraph<int, Edge<int>>)null!));
    }

    private static GraphViewRequestHandler Handler(string html = "<!DOCTYPE html>") =>
        new(html, Token, Source(Graph.CreateUndirected<int>([(1, 2), (2, 3)]), new GraphViewOptions<int, Edge<int>>()), Host);

    private static IRouteSource Source<TVertex, TEdge>(IReadOnlyDirectedGraph<TVertex, TEdge> graph, GraphViewOptions<TVertex, TEdge> options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        new LiveRouteSource<TVertex>(ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: true, options));

    private static IRouteSource Source<TVertex, TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph, GraphViewOptions<TVertex, TEdge> options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        new LiveRouteSource<TVertex>(ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: false, options));

    private static string Page<TVertex, TEdge>(IReadOnlyDirectedGraph<TVertex, TEdge> graph, GraphViewOptions<TVertex, TEdge> options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        GraphView.Render(ViewModelBuilder.Build(ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: true, options), options, live: true), options.Title);

    private static string Page<TVertex, TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph, GraphViewOptions<TVertex, TEdge> options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        GraphView.Render(ViewModelBuilder.Build(ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: false, options), options, live: true), options.Title);

    private static string[] Labels<TEdge>(IReadOnlyDirectedGraph<string, TEdge> graph, GraphViewOptions<string, TEdge> options)
        where TEdge : IEdge<string> =>
        [.. GraphViewTests.Data(GraphView.ToHtml(graph, options)).GetProperty("labels").EnumerateArray().Select(l => l.GetString()!)];

    private static List<string> Walk(Road[] roads, string[] labels, int[] parents, string from, string to)
    {
        var walked = new List<string> { to };
        for (var v = Array.IndexOf(labels, to); labels[v] != from;)
        {
            v = Array.IndexOf(labels, roads[parents[v]].Source);
            walked.Insert(0, labels[v]);
        }

        return walked;
    }

    private static async Task<(int[] Parents, float[] Distances)> Decode(Routes tree)
    {
        await Assert.That(tree.Available).IsTrue();
        await Assert.That(tree.Live).IsTrue();
        return (Ints(tree.Parents!), Floats(tree.Distances!));
    }

    private static int[] Ints(string base64)
    {
        var bytes = Convert.FromBase64String(base64);
        return [.. Enumerable.Range(0, bytes.Length / 4).Select(i => BitConverter.ToInt32(bytes, i * 4))];
    }

    private static float[] Floats(string base64)
    {
        var bytes = Convert.FromBase64String(base64);
        return [.. Enumerable.Range(0, bytes.Length / 4).Select(i => BitConverter.ToSingle(bytes, i * 4))];
    }
}
