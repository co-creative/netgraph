namespace Net.Code.Graph.UnitTests.Structures;

public sealed class InEdgesTests
{
    [Test]
    public async Task In_edges_are_listed_in_insertion_order_with_parallel_edges_and_self_loops()
    {
        var graph = Graph.CreateDirected<string>([("a", "c"), ("b", "c"), ("c", "c"), ("a", "c"), ("c", "d")]);

        await Assert.That(graph.InEdges("c")).IsEquivalentTo([new Edge<string>("a", "c"), new Edge<string>("b", "c"), new Edge<string>("c", "c"), new Edge<string>("a", "c")], CollectionOrdering.Matching);
        await Assert.That(graph.InEdges("a")).IsEmpty();
    }

    [Test]
    public async Task Quickstart_example_matches()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (1, 3), (2, 4)]);

        await Assert.That(graph.InEdges(4)).IsEquivalentTo([new Edge<int>(2, 4)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task An_unknown_vertex_has_no_in_edges_like_it_has_no_out_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        await Assert.That(graph.InEdges("x")).IsEmpty();
        await Assert.That(graph.OutEdges("x")).IsEmpty();
    }

    [Test]
    public async Task In_edges_follow_additions_and_removals()
    {
        var graph = Graph.CreateDirected<string>([("a", "c")]);
        await Assert.That(graph.InEdges("c")).HasSingleItem();

        graph.AddEdge(("b", "c"));
        await Assert.That(graph.InEdges("c").Count()).IsEqualTo(2);

        graph.RemoveVertex("a");
        await Assert.That(graph.InEdges("c")).IsEquivalentTo([new Edge<string>("b", "c")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task In_edges_taken_before_a_change_keep_their_contents()
    {
        var graph = Graph.CreateDirected<string>([("a", "c"), ("b", "c")]);
        var before = graph.InEdges("c");

        graph.RemoveEdge(("a", "c"));

        await Assert.That(before).IsEquivalentTo([new Edge<string>("a", "c"), new Edge<string>("b", "c")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Every_edge_appears_once_as_out_edge_of_its_source_and_once_as_in_edge_of_its_target()
    {
        var random = new Random(7);
        var graph = Graph.CreateDirected<int>([.. Enumerable.Range(0, 400).Select(_ => new Edge<int>(random.Next(60), random.Next(60)))]);

        var incoming = graph.Vertices.SelectMany(graph.InEdges).ToList();
        var outgoing = graph.Vertices.SelectMany(graph.OutEdges).ToList();

        await Assert.That(incoming.Count).IsEqualTo(graph.EdgeCount);
        await Assert.That(incoming.Order(EdgeOrder.Instance)).IsEquivalentTo(outgoing.Order(EdgeOrder.Instance), CollectionOrdering.Matching);
        foreach (var v in graph.Vertices)
        {
            foreach (var e in graph.InEdges(v))
            {
                await Assert.That(e.Target).IsEqualTo(v);
            }
        }
    }

    [Test]
    public async Task Other_graph_implementations_get_in_edges_from_the_interface()
    {
        IReadOnlyDirectedGraph<string, Edge<string>> graph = new ListGraph([("a", "b"), ("c", "b"), ("b", "a")]);

        await Assert.That(graph.InEdges("b")).IsEquivalentTo([new Edge<string>("a", "b"), new Edge<string>("c", "b")], CollectionOrdering.Matching);
    }

    [Test]
    public void Null_vertex_is_rejected()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        Assert.ThrowsExactly<ArgumentNullException>(() => graph.InEdges(null!));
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
