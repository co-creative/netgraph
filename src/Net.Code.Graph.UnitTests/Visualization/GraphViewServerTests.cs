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

    [Fact]
    public void Live_trees_match_the_precomputed_routes_of_the_static_page()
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
            var (parents, distances) = Decode(source.TreeFrom(s));
            Assert.Equal(staticDistances.AsSpan(s * n, n).ToArray(), distances);
            Assert.Equal(staticParents.AsSpan(s * n, n).ToArray(), parents);
        }
    }

    [Fact]
    public void Live_tree_follows_the_library_route()
    {
        var graph = Graph.CreateDirected<string, Road>(RouteMap);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };
        var labels = Labels(graph, options);
        var (parents, distances) = Decode(Source(graph, options).TreeFrom(Array.IndexOf(labels, "A")));

        var f = Array.IndexOf(labels, "F");
        Assert.Equal(6f, distances[f]);
        Assert.Equal(graph.ShortestPath("A", "F", road => road.Km)!.Vertices, Walk(RouteMap, labels, parents, "A", "F"));
        Assert.True(float.IsNaN(Decode(Source(graph, options).TreeFrom(f)).Distances[Array.IndexOf(labels, "A")]));
    }

    [Fact]
    public void Zero_weight_cycles_do_not_create_parent_cycles()
    {
        Road[] roads = [new("a", "b", 0), new("b", "a", 0), new("b", "c", 0), new("c", "b", 0), new("c", "d", 1)];
        var graph = Graph.CreateDirected<string, Road>(roads);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };
        var labels = Labels(graph, options);

        var (parents, distances) = Decode(Source(graph, options).TreeFrom(Array.IndexOf(labels, "a")));

        Assert.Equal(1f, distances[Array.IndexOf(labels, "d")]);
        Assert.Equal(["a", "b", "c", "d"], Walk(roads, labels, parents, "a", "d"));
    }

    [Fact]
    public void Negative_weights_use_Bellman_Ford_and_a_reachable_negative_cycle_is_reported_per_source()
    {
        Road[] roads = [new("a", "b", 4), new("a", "c", 1), new("c", "b", -2), new("x", "y", 1), new("y", "x", -3)];
        var graph = Graph.CreateDirected<string, Road>(roads);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };
        var labels = Labels(graph, options);
        var source = Source(graph, options);

        Assert.Equal(-1f, Decode(source.TreeFrom(Array.IndexOf(labels, "a"))).Distances[Array.IndexOf(labels, "b")]);
        var fromX = source.TreeFrom(Array.IndexOf(labels, "x"));
        Assert.False(fromX.Available);
        Assert.Contains("negative cycle", fromX.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Undirected_graphs_with_a_negative_weight_have_no_routes()
    {
        var graph = Graph.CreateUndirected<string, Road>([new("a", "b", -1)]);
        var options = new GraphViewOptions<string, Road> { EdgeWeight = road => road.Km };

        var routes = GraphViewTests.Data(Page(graph, options)).GetProperty("routes");
        var tree = Source(graph, options).TreeFrom(0);

        Assert.False(routes.GetProperty("available").GetBoolean());
        Assert.True(routes.GetProperty("live").GetBoolean());
        Assert.False(tree.Available);
        Assert.Contains("negative weight", tree.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void A_live_page_has_no_precomputed_routes_whatever_its_size()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3)]);

        var routes = GraphViewTests.Data(Page(graph, new GraphViewOptions<int, Edge<int>> { RouteVertexLimit = 1 })).GetProperty("routes");

        Assert.True(routes.GetProperty("available").GetBoolean());
        Assert.True(routes.GetProperty("live").GetBoolean());
        Assert.False(routes.TryGetProperty("parents", out _));
    }

    [Fact]
    public void Handler_serves_the_page_under_the_token()
    {
        var response = Handler("<!DOCTYPE html>page").Handle(new("GET", $"/{Token}/", Host));

        Assert.Equal(200, response.StatusCode);
        Assert.StartsWith("text/html", response.ContentType, StringComparison.Ordinal);
        Assert.Equal("<!DOCTYPE html>page", Encoding.UTF8.GetString(response.Body));
    }

    [Fact]
    public void Handler_redirects_the_token_without_a_trailing_slash()
    {
        var response = Handler().Handle(new("GET", $"/{Token}", Host));

        Assert.Equal(308, response.StatusCode);
        Assert.Equal($"/{Token}/", response.Location);
    }

    [Fact]
    public void Handler_answers_a_tree_as_json()
    {
        var response = Handler().Handle(new("GET", $"/{Token}/tree?from=0", Host));

        Assert.Equal(200, response.StatusCode);
        Assert.StartsWith("application/json", response.ContentType, StringComparison.Ordinal);
        var json = JsonDocument.Parse(response.Body).RootElement;
        Assert.True(json.GetProperty("available").GetBoolean());
        Assert.Equal(3 * sizeof(int), Convert.FromBase64String(json.GetProperty("parents").GetString()!).Length);
    }

    [Theory]
    [InlineData("GET", "/", Host, 404)]
    [InlineData("GET", "/0123456789abcdef0123456789abcdee/", Host, 404)]
    [InlineData("GET", "/" + Token + "/other", Host, 404)]
    [InlineData("GET", "/" + Token + "/", "evil.example", 400)]
    [InlineData("GET", "/" + Token + "/", null, 400)]
    [InlineData("POST", "/" + Token + "/tree?from=0", Host, 405)]
    [InlineData("GET", "/" + Token + "/tree", Host, 400)]
    [InlineData("GET", "/" + Token + "/tree?from=x", Host, 400)]
    [InlineData("GET", "/" + Token + "/tree?from=-1", Host, 400)]
    [InlineData("GET", "/" + Token + "/tree?from=3", Host, 400)]
    public void Handler_refuses_everything_else(string method, string target, string? host, int status)
    {
        Assert.Equal(status, Handler().Handle(new(method, target, host)).StatusCode);
    }

    [Fact]
    public void Handler_answers_500_with_the_reason_when_a_tree_cannot_be_computed()
    {
        var handler = new GraphViewRequestHandler("<!DOCTYPE html>", Token, new FailingRouteSource(), Host);

        var response = handler.Handle(new("GET", $"/{Token}/tree?from=1", Host));

        Assert.Equal(500, response.StatusCode);
        Assert.StartsWith("text/plain", response.ContentType, StringComparison.Ordinal);
        Assert.Contains("The route could not be computed: search failed", Encoding.UTF8.GetString(response.Body), StringComparison.Ordinal);
    }

    private sealed class FailingRouteSource : IRouteSource
    {
        public int VertexCount => 3;

        public Routes TreeFrom(int source) => throw new InvalidOperationException("search failed");
    }

    [Fact]
    public void Request_heads_are_parsed_strictly()
    {
        Assert.Equal(new GraphViewRequest("GET", "/x/tree?from=1", "127.0.0.1:80"), GraphViewRequest.Parse("GET /x/tree?from=1 HTTP/1.1\r\nhost: 127.0.0.1:80\r\nAccept: */*"));
        Assert.Null(GraphViewRequest.Parse(string.Empty));
        Assert.Null(GraphViewRequest.Parse("GET x HTTP/1.1"));
        Assert.Null(GraphViewRequest.Parse("GET /x SPDY/3"));
        Assert.Null(GraphViewRequest.Parse("GET /x HTTP/1.1\r\nHost: a\r\nHost: b"));
    }

    [Fact]
    public async Task Server_listens_on_loopback_and_answers_routes_until_disposed()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);
        using var http = new HttpClient();
        Uri url;

        await using (var server = GraphViewServer.Start(graph))
        {
            url = server.Url;
            Assert.Equal("127.0.0.1", url.Host);
            Assert.EndsWith("/", url.AbsolutePath, StringComparison.Ordinal);

            var page = await http.GetStringAsync(url);
            Assert.True(GraphViewTests.Data(page).GetProperty("routes").GetProperty("live").GetBoolean());

            var tree = JsonDocument.Parse(await http.GetStringAsync(new Uri(url, "tree?from=0"))).RootElement;
            Assert.True(tree.GetProperty("available").GetBoolean());

            using var wrongToken = await http.GetAsync(new Uri(url, "/0000/"));
            Assert.Equal(HttpStatusCode.NotFound, wrongToken.StatusCode);
        }

        await Assert.ThrowsAsync<HttpRequestException>(() => http.GetStringAsync(url));
    }

    [Fact]
    public void Server_rejects_a_missing_graph()
    {
        Assert.Throws<ArgumentNullException>(() => GraphViewServer.Start((IReadOnlyDirectedGraph<int, Edge<int>>)null!));
        Assert.Throws<ArgumentNullException>(() => GraphViewServer.Start((IReadOnlyUndirectedGraph<int, Edge<int>>)null!));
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

    private static (int[] Parents, float[] Distances) Decode(Routes tree)
    {
        Assert.True(tree.Available, tree.Reason);
        Assert.True(tree.Live);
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
