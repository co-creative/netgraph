namespace Net.Code.Graph.UnitTests.Structures;

public sealed class GraphRemovalTests
{
    [Test]
    public async Task Quickstart_example_matches()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

        graph.RemoveEdge(("a", "c"));
        graph.RemoveVertex("b");
        await Assert.That(graph.RemoveEdgeWhere(edge => edge.Source == "x")).IsEqualTo(0);

        await Assert.That(graph.Vertices).IsEquivalentTo(["a", "c"], CollectionOrdering.Matching);
        await Assert.That(graph.EdgeCount).IsEqualTo(0);
    }

    [Test]
    public async Task Removing_an_edge_keeps_its_endpoints_and_the_order_of_the_rest()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

        await Assert.That(graph.RemoveEdge(("b", "c"))).IsTrue();

        await Assert.That(graph.Vertices).IsEquivalentTo(["a", "b", "c"], CollectionOrdering.Matching);
        await Assert.That(graph.Edges).IsEquivalentTo([new Edge<string>("a", "b"), new Edge<string>("a", "c")], CollectionOrdering.Matching);
        await Assert.That(graph.EdgeCount).IsEqualTo(2);
        await Assert.That(graph.OutEdges("b")).IsEmpty();
    }

    [Test]
    public async Task Removing_one_of_parallel_edges_removes_only_the_first()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("a", "b")]);

        await Assert.That(graph.RemoveEdge(("a", "b"))).IsTrue();

        await Assert.That(graph.EdgeCount).IsEqualTo(1);
        await Assert.That(graph.OutEdges("a")).HasSingleItem();
    }

    [Test]
    public async Task Removing_a_missing_edge_or_vertex_returns_false_and_changes_nothing()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        await Assert.That(graph.RemoveEdge(("b", "a"))).IsFalse();
        await Assert.That(graph.RemoveEdge(("x", "y"))).IsFalse();
        await Assert.That(graph.RemoveVertex("x")).IsFalse();

        await Assert.That(graph.VertexCount).IsEqualTo(2);
        await Assert.That(graph.EdgeCount).IsEqualTo(1);
    }

    [Test]
    public async Task Removing_a_directed_vertex_removes_its_incoming_and_outgoing_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("a", "c")]);

        await Assert.That(graph.RemoveVertex("b")).IsTrue();

        await Assert.That(graph.ContainsVertex("b")).IsFalse();
        await Assert.That(graph.Vertices).IsEquivalentTo(["a", "c"], CollectionOrdering.Matching);
        await Assert.That(graph.Edges).IsEquivalentTo([new Edge<string>("c", "a"), new Edge<string>("a", "c")], CollectionOrdering.Matching);
        await Assert.That(graph.OutEdges("a")).IsEquivalentTo([new Edge<string>("a", "c")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Removing_an_undirected_vertex_removes_its_incident_edges_and_self_loops()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "b"), ("c", "b"), ("a", "c")]);

        await Assert.That(graph.RemoveVertex("b")).IsTrue();

        await Assert.That(graph.Vertices).IsEquivalentTo(["a", "c"], CollectionOrdering.Matching);
        await Assert.That(graph.Edges).IsEquivalentTo([new Edge<string>("a", "c")], CollectionOrdering.Matching);
        await Assert.That(graph.AdjacentEdges("c")).IsEquivalentTo([new Edge<string>("a", "c")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Removing_an_undirected_edge_removes_it_from_both_endpoints()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);

        await Assert.That(graph.RemoveEdge(("a", "b"))).IsTrue();

        await Assert.That(graph.AdjacentEdges("a")).IsEmpty();
        await Assert.That(graph.AdjacentEdges("b")).IsEquivalentTo([new Edge<string>("b", "c")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_removed_vertex_can_be_added_again_and_goes_to_the_end()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);

        graph.RemoveVertex("a");
        graph.AddEdge(("c", "a"));

        await Assert.That(graph.Vertices).IsEquivalentTo(["b", "c", "a"], CollectionOrdering.Matching);
        await Assert.That(graph.Edges).IsEquivalentTo([new Edge<string>("b", "c"), new Edge<string>("c", "a")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Bulk_removal_returns_the_number_removed()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 4), (4, 5), (5, 1)]);

        await Assert.That(graph.RemoveEdgeWhere(edge => edge.Source % 2 == 0)).IsEqualTo(2);
        await Assert.That(graph.EdgeCount).IsEqualTo(3);

        await Assert.That(graph.RemoveVertexWhere(vertex => vertex > 3)).IsEqualTo(2);
        await Assert.That(graph.Vertices).IsEquivalentTo([1, 2, 3], CollectionOrdering.Matching);
        await Assert.That(graph.Edges).IsEquivalentTo([new Edge<int>(1, 2)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Algorithms_see_the_graph_after_removal()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);
        await Assert.That(graph.ShortestPaths("a").DistanceTo("c")).IsEqualTo(1);

        graph.RemoveEdge(("a", "c"));

        await Assert.That(graph.ShortestPaths("a").DistanceTo("c")).IsEqualTo(2);
        graph.RemoveVertex("b");
        await Assert.That(graph.ShortestPaths("a").DistanceTo("c")).IsNull();
    }

    [Test]
    public async Task Results_and_lists_taken_before_a_removal_do_not_change()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);
        var paths = graph.ShortestPaths("a");
        var vertices = graph.Vertices;
        var edges = graph.Edges;

        graph.RemoveVertex("b");
        graph.AddEdge(("c", "d"));
        _ = graph.Edges; // forces the storage to compact

        await Assert.That(paths.DistanceTo("c")).IsEqualTo(2);
        await Assert.That(paths.TryGetPath("c", out var path)).IsTrue();
        await Assert.That(path!.Vertices).IsEquivalentTo(["a", "b", "c"], CollectionOrdering.Matching);
        await Assert.That(vertices).IsEquivalentTo(["a", "b", "c"], CollectionOrdering.Matching);
        await Assert.That(edges).IsEquivalentTo([new Edge<string>("a", "b"), new Edge<string>("b", "c")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Concurrent_readers_after_a_removal_see_one_consistent_graph()
    {
        var graph = Graph.CreateDirected<int>([.. Enumerable.Range(0, 2_000).Select(i => new Edge<int>(i, i + 1))]);
        graph.RemoveVertexWhere(vertex => vertex % 10 == 5);

        var results = new int[16];
        Parallel.For(0, results.Length, i => results[i] = (i % 3) switch
        {
            0 => graph.Edges.Count,
            1 => graph.Vertices.Count,
            _ => graph.BreadthFirst(0).Count,
        });

        foreach (var count in results.Where((_, i) => i % 3 == 0))
        {
            await Assert.That(count).IsEqualTo(1_600);
        }
        foreach (var count in results.Where((_, i) => i % 3 == 1))
        {
            await Assert.That(count).IsEqualTo(1_801);
        }
        foreach (var count in results.Where((_, i) => i % 3 == 2))
        {
            await Assert.That(count).IsEqualTo(5);
        }
    }

    [Test]
    public void Removing_while_enumerating_adjacency_throws()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("a", "c")]);

        Assert.ThrowsExactly<InvalidOperationException>(() =>
        {
            foreach (var edge in graph.OutEdges("a"))
            {
                graph.RemoveEdge(edge);
            }
        });
    }

    [Test]
    public void Null_arguments_are_rejected()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        Assert.ThrowsExactly<ArgumentNullException>(() => graph.RemoveVertex(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.RemoveVertexWhere(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.RemoveEdgeWhere(null!));
    }
}
