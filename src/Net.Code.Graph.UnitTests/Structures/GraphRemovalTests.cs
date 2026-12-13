using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Structures;

public sealed class GraphRemovalTests
{
    [Fact]
    public void Quickstart_example_matches()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

        graph.RemoveEdge(("a", "c"));
        graph.RemoveVertex("b");
        Assert.Equal(0, graph.RemoveEdgeWhere(edge => edge.Source == "x"));

        Assert.Equal(["a", "c"], graph.Vertices);
        Assert.Equal(0, graph.EdgeCount);
    }

    [Fact]
    public void Removing_an_edge_keeps_its_endpoints_and_the_order_of_the_rest()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

        Assert.True(graph.RemoveEdge(("b", "c")));

        Assert.Equal(["a", "b", "c"], graph.Vertices);
        Assert.Equal([new Edge<string>("a", "b"), new Edge<string>("a", "c")], graph.Edges);
        Assert.Equal(2, graph.EdgeCount);
        Assert.Empty(graph.OutEdges("b"));
    }

    [Fact]
    public void Removing_one_of_parallel_edges_removes_only_the_first()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("a", "b")]);

        Assert.True(graph.RemoveEdge(("a", "b")));

        Assert.Equal(1, graph.EdgeCount);
        Assert.Single(graph.OutEdges("a"));
    }

    [Fact]
    public void Removing_a_missing_edge_or_vertex_returns_false_and_changes_nothing()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        Assert.False(graph.RemoveEdge(("b", "a")));
        Assert.False(graph.RemoveEdge(("x", "y")));
        Assert.False(graph.RemoveVertex("x"));

        Assert.Equal(2, graph.VertexCount);
        Assert.Equal(1, graph.EdgeCount);
    }

    [Fact]
    public void Removing_a_directed_vertex_removes_its_incoming_and_outgoing_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("a", "c")]);

        Assert.True(graph.RemoveVertex("b"));

        Assert.False(graph.ContainsVertex("b"));
        Assert.Equal(["a", "c"], graph.Vertices);
        Assert.Equal([new Edge<string>("c", "a"), new Edge<string>("a", "c")], graph.Edges);
        Assert.Equal([new Edge<string>("a", "c")], graph.OutEdges("a"));
    }

    [Fact]
    public void Removing_an_undirected_vertex_removes_its_incident_edges_and_self_loops()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "b"), ("c", "b"), ("a", "c")]);

        Assert.True(graph.RemoveVertex("b"));

        Assert.Equal(["a", "c"], graph.Vertices);
        Assert.Equal([new Edge<string>("a", "c")], graph.Edges);
        Assert.Equal([new Edge<string>("a", "c")], graph.AdjacentEdges("c"));
    }

    [Fact]
    public void Removing_an_undirected_edge_removes_it_from_both_endpoints()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);

        Assert.True(graph.RemoveEdge(("a", "b")));

        Assert.Empty(graph.AdjacentEdges("a"));
        Assert.Equal([new Edge<string>("b", "c")], graph.AdjacentEdges("b"));
    }

    [Fact]
    public void A_removed_vertex_can_be_added_again_and_goes_to_the_end()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);

        graph.RemoveVertex("a");
        graph.AddEdge(("c", "a"));

        Assert.Equal(["b", "c", "a"], graph.Vertices);
        Assert.Equal([new Edge<string>("b", "c"), new Edge<string>("c", "a")], graph.Edges);
    }

    [Fact]
    public void Bulk_removal_returns_the_number_removed()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 4), (4, 5), (5, 1)]);

        Assert.Equal(2, graph.RemoveEdgeWhere(edge => edge.Source % 2 == 0));
        Assert.Equal(3, graph.EdgeCount);

        Assert.Equal(2, graph.RemoveVertexWhere(vertex => vertex > 3));
        Assert.Equal([1, 2, 3], graph.Vertices);
        Assert.Equal([new Edge<int>(1, 2)], graph.Edges);
    }

    [Fact]
    public void Algorithms_see_the_graph_after_removal()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);
        Assert.Equal(1, graph.ShortestPaths("a").DistanceTo("c"));

        graph.RemoveEdge(("a", "c"));

        Assert.Equal(2, graph.ShortestPaths("a").DistanceTo("c"));
        graph.RemoveVertex("b");
        Assert.Null(graph.ShortestPaths("a").DistanceTo("c"));
    }

    [Fact]
    public void Results_and_lists_taken_before_a_removal_do_not_change()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);
        var paths = graph.ShortestPaths("a");
        var vertices = graph.Vertices;
        var edges = graph.Edges;

        graph.RemoveVertex("b");
        graph.AddEdge(("c", "d"));
        _ = graph.Edges; // forces the storage to compact

        Assert.Equal(2, paths.DistanceTo("c"));
        Assert.True(paths.TryGetPath("c", out var path));
        Assert.Equal(["a", "b", "c"], path.Vertices);
        Assert.Equal(["a", "b", "c"], vertices);
        Assert.Equal([new Edge<string>("a", "b"), new Edge<string>("b", "c")], edges);
    }

    [Fact]
    public void Concurrent_readers_after_a_removal_see_one_consistent_graph()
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

        Assert.All(results.Where((_, i) => i % 3 == 0), count => Assert.Equal(1_600, count));
        Assert.All(results.Where((_, i) => i % 3 == 1), count => Assert.Equal(1_801, count));
        Assert.All(results.Where((_, i) => i % 3 == 2), count => Assert.Equal(5, count));
    }

    [Fact]
    public void Removing_while_enumerating_adjacency_throws()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("a", "c")]);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var edge in graph.OutEdges("a"))
            {
                graph.RemoveEdge(edge);
            }
        });
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);

        Assert.Throws<ArgumentNullException>(() => graph.RemoveVertex(null!));
        Assert.Throws<ArgumentNullException>(() => graph.RemoveVertexWhere(null!));
        Assert.Throws<ArgumentNullException>(() => graph.RemoveEdgeWhere(null!));
    }
}
