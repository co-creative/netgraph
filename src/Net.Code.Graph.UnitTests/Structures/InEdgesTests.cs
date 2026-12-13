using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Structures;

public sealed class InEdgesTests
{
    [Fact]
    public void In_edges_are_listed_in_insertion_order_with_parallel_edges_and_self_loops()
    {
        var graph = Graph.CreateDirected<string>([("a", "c"), ("b", "c"), ("c", "c"), ("a", "c"), ("c", "d")]);

        Assert.Equal(
            [new Edge<string>("a", "c"), new Edge<string>("b", "c"), new Edge<string>("c", "c"), new Edge<string>("a", "c")],
            graph.InEdges("c"));
        Assert.Empty(graph.InEdges("a"));
    }

    [Fact]
    public void Quickstart_example_matches()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (1, 3), (2, 4)]);

        Assert.Equal([new Edge<int>(2, 4)], graph.InEdges(4));
    }

    [Fact]
    public void An_unknown_vertex_has_no_in_edges_like_it_has_no_out_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        Assert.Empty(graph.InEdges("x"));
        Assert.Empty(graph.OutEdges("x"));
    }

    [Fact]
    public void In_edges_follow_additions_and_removals()
    {
        var graph = Graph.CreateDirected<string>([("a", "c")]);
        Assert.Single(graph.InEdges("c"));

        graph.AddEdge(("b", "c"));
        Assert.Equal(2, graph.InEdges("c").Count());

        graph.RemoveVertex("a");
        Assert.Equal([new Edge<string>("b", "c")], graph.InEdges("c"));
    }

    [Fact]
    public void In_edges_taken_before_a_change_keep_their_contents()
    {
        var graph = Graph.CreateDirected<string>([("a", "c"), ("b", "c")]);
        var before = graph.InEdges("c");

        graph.RemoveEdge(("a", "c"));

        Assert.Equal([new Edge<string>("a", "c"), new Edge<string>("b", "c")], before);
    }

    [Fact]
    public void Every_edge_appears_once_as_out_edge_of_its_source_and_once_as_in_edge_of_its_target()
    {
        var random = new Random(7);
        var graph = Graph.CreateDirected<int>([.. Enumerable.Range(0, 400).Select(_ => new Edge<int>(random.Next(60), random.Next(60)))]);

        var incoming = graph.Vertices.SelectMany(graph.InEdges).ToList();
        var outgoing = graph.Vertices.SelectMany(graph.OutEdges).ToList();

        Assert.Equal(graph.EdgeCount, incoming.Count);
        Assert.Equal(outgoing.Order(EdgeOrder.Instance), incoming.Order(EdgeOrder.Instance));
        Assert.All(graph.Vertices, v => Assert.All(graph.InEdges(v), e => Assert.Equal(v, e.Target)));
    }

    [Fact]
    public void Other_graph_implementations_get_in_edges_from_the_interface()
    {
        IReadOnlyDirectedGraph<string, Edge<string>> graph = new ListGraph([("a", "b"), ("c", "b"), ("b", "a")]);

        Assert.Equal([new Edge<string>("a", "b"), new Edge<string>("c", "b")], graph.InEdges("b"));
    }

    [Fact]
    public void Null_vertex_is_rejected()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        Assert.Throws<ArgumentNullException>(() => graph.InEdges(null!));
    }

    private sealed class EdgeOrder : IComparer<Edge<int>>
    {
        public static readonly EdgeOrder Instance = new();

        public int Compare(Edge<int> x, Edge<int> y) => (x.Source, x.Target).CompareTo((y.Source, y.Target));
    }

    /// <summary>A minimal outside implementation that relies on the interface's default members.</summary>
    private sealed class ListGraph(Edge<string>[] edges) : IReadOnlyDirectedGraph<string, Edge<string>>
    {
        public IEqualityComparer<string> VertexComparer => StringComparer.Ordinal;

        public IEnumerable<string> Vertices => edges.SelectMany(e => new[] { e.Source, e.Target }).Distinct();

        public IEnumerable<Edge<string>> Edges => edges;

        public int VertexCount => Vertices.Count();

        public int EdgeCount => edges.Length;

        public bool ContainsVertex(string vertex) => Vertices.Contains(vertex);

        public IEnumerable<Edge<string>> OutEdges(string vertex) => edges.Where(e => e.Source == vertex);
    }
}
