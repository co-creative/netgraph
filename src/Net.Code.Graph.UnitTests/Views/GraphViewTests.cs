using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Views;

public sealed class GraphViewTests
{
    [Fact]
    public void Reversed_swaps_out_and_in_edges_and_keeps_the_original_edge()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

        var reversed = graph.Reversed();

        Assert.Equal(3, reversed.VertexCount);
        Assert.Equal(3, reversed.EdgeCount);
        Assert.Equal([("c", "b"), ("c", "a")], reversed.OutEdges("c").Select(e => (e.Source, e.Target)));
        Assert.Equal([("b", "a"), ("c", "a")], reversed.InEdges("a").Select(e => (e.Source, e.Target)));
        Assert.Equal(new Edge<string>("b", "c"), reversed.OutEdges("c").First().Original);
        Assert.Same(graph, reversed.Graph);
    }

    [Fact]
    public void Reversed_breadth_first_search_finds_what_depends_on_a_vertex()
    {
        var graph = Graph.CreateDirected<string>([("app", "lib"), ("lib", "core"), ("tool", "core"), ("core", "runtime")]);

        var dependents = graph.Reversed().BreadthFirst("core").VisitOrder;

        Assert.Equal(["core", "lib", "tool", "app"], dependents);
    }

    [Fact]
    public void Views_follow_later_changes_to_the_graph()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);
        var reversed = graph.Reversed();
        var undirected = graph.AsUndirected();
        var subgraph = graph.Subgraph(vertexPredicate: v => v < 10);

        Assert.Equal(1, reversed.EdgeCount);
        Assert.NotNull(reversed.ShortestPath(2, 1));

        graph.AddEdge((2, 3));
        graph.AddEdge((3, 42));
        graph.RemoveEdge((1, 2));

        Assert.Equal(2, reversed.EdgeCount);
        Assert.Null(reversed.ShortestPath(2, 1));
        Assert.NotNull(reversed.ShortestPath(3, 2));
        Assert.Equal(2, undirected.EdgeCount);
        Assert.Equal([1, 2, 3], subgraph.Vertices);
        Assert.Equal([new Edge<int>(2, 3)], subgraph.Edges);
        Assert.False(subgraph.ContainsVertex(42));
    }

    [Fact]
    public void AsUndirected_connects_both_ways_and_matches_weak_components()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (3, 2), (4, 5), (6, 6)]);
        graph.AddVertex(7);

        var undirected = graph.AsUndirected();

        Assert.Equal(7, undirected.VertexCount);
        Assert.Equal(4, undirected.EdgeCount);
        Assert.Equal([new Edge<int>(1, 2), new Edge<int>(3, 2)], undirected.AdjacentEdges(2));
        Assert.Equal([new Edge<int>(6, 6)], undirected.AdjacentEdges(6));
        Assert.Equal(
            graph.WeaklyConnectedComponents().Components.Select(c => c.ToArray()),
            undirected.ConnectedComponents().Components.Select(c => c.ToArray()));
        Assert.Equal([1, 2, 3], undirected.ShortestPath(1, 3)!.Vertices);
    }

    [Fact]
    public void Subgraph_keeps_edges_whose_endpoints_and_edge_match()
    {
        var graph = Graph.CreateUndirected<string, Road>(
        [
            new("a", "b", Open: true),
            new("b", "c", Open: false),
            new("a", "d", Open: true),
            new("d", "c", Open: true),
            new("x", "c", Open: true),
        ]);

        var open = graph.Subgraph(vertexPredicate: v => v != "x", edgePredicate: road => road.Open);

        Assert.Equal(["a", "b", "c", "d"], open.Vertices);
        Assert.Equal(3, open.EdgeCount);
        Assert.Equal(["a", "d", "c"], open.ShortestPath("a", "c")!.Vertices);
        Assert.Empty(open.AdjacentEdges("x"));
        Assert.Same(graph, open.Graph);
    }

    [Fact]
    public void Induced_subgraph_keeps_the_edges_between_the_given_vertices()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1), (3, 4)]);

        var triangle = graph.Subgraph([1, 2, 3, 99]);

        Assert.Equal([1, 2, 3], triangle.Vertices);
        Assert.Equal(3, triangle.EdgeCount);
        Assert.Single(triangle.StronglyConnectedComponents().Components);
        Assert.Empty(triangle.OutEdges(99));
    }

    [Fact]
    public void Views_compose()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 4)]);

        var view = graph.Reversed().Subgraph(vertexPredicate: v => v != 4).AsUndirected();

        Assert.Equal([1, 2, 3], view.Vertices);
        Assert.Equal(2, view.EdgeCount);
        Assert.Equal(new Edge<int>(2, 3), view.AdjacentEdges(3).Single().Original);
    }

    [Fact]
    public void Algorithms_that_read_through_the_interfaces_work_on_views()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1), (3, 4), (4, 5)]);

        var pageRank = graph.Subgraph(vertexPredicate: v => v <= 3).PageRank();
        var flow = graph.Reversed().EdmondsKarpMaxFlow(5, 1, _ => 1);

        Assert.Equal(3, pageRank.Scores.Count);
        Assert.Equal(1, flow.MaxFlow);
    }

    [Fact]
    public void Views_reject_null_arguments()
    {
        IReadOnlyDirectedGraph<int, Edge<int>> missing = null!;
        var graph = Graph.CreateDirected<int>([(1, 2)]);

        Assert.Throws<ArgumentNullException>(() => missing.Reversed());
        Assert.Throws<ArgumentNullException>(() => missing.AsUndirected());
        Assert.Throws<ArgumentNullException>(() => missing.Subgraph());
        Assert.Throws<ArgumentNullException>(() => graph.Subgraph((IEnumerable<int>)null!));
    }

    public static TheoryData<int> Seeds() => [.. Enumerable.Range(0, 150)];

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Views_give_the_same_answers_as_the_graphs_they_stand_for(int seed)
    {
        var shape = GraphShape.Create(seed);
        var graph = Graph.CreateDirected<int, WEdge<int>>();
        foreach (var vertex in shape.IsolatedFirst)
        {
            graph.AddVertex(vertex);
        }

        foreach (var (source, target, weight) in shape.Edges)
        {
            graph.AddEdge(new WEdge<int>(source, target, weight));
        }

        var random = new Random(seed);
        var keepVertex = Enumerable.Range(0, shape.VertexCount).Select(_ => random.Next(5) > 0).ToArray();
        var salt = random.Next(4);
        bool KeepEdge(WEdge<int> edge) => ((edge.Source * 31) + edge.Target + edge.Weight + salt) % 4 != 0;

        // Materialized equivalents.
        var reversed = Graph.CreateDirected<int, WEdge<int>>();
        var undirected = Graph.CreateUndirected<int, WEdge<int>>();
        var filtered = Graph.CreateDirected<int, WEdge<int>>();
        foreach (var vertex in graph.Vertices)
        {
            reversed.AddVertex(vertex);
            undirected.AddVertex(vertex);
            if (keepVertex[vertex])
            {
                filtered.AddVertex(vertex);
            }
        }

        foreach (var edge in graph.Edges)
        {
            reversed.AddEdge(edge with { Source = edge.Target, Target = edge.Source });
            undirected.AddEdge(edge);
            if (keepVertex[edge.Source] && keepVertex[edge.Target] && KeepEdge(edge))
            {
                filtered.AddEdge(edge);
            }
        }

        var reversedView = graph.Reversed();
        var undirectedView = graph.AsUndirected();
        var filteredView = graph.Subgraph(
            vertexPredicate: v => keepVertex[v],
            edgePredicate: KeepEdge);

        Assert.Equal(filtered.Vertices, filteredView.Vertices);
        Assert.Equal(filtered.Edges, filteredView.Edges);

        foreach (var source in graph.Vertices)
        {
            Assert.Equal(
                Distances(reversed.Dijkstra(source, e => e.Weight), graph.Vertices),
                Distances(reversedView.Dijkstra(source, e => e.Original.Weight), graph.Vertices));
            Assert.Equal(
                Distances(undirected.Dijkstra(source, e => e.Weight), graph.Vertices),
                Distances(undirectedView.Dijkstra(source, e => e.Weight), graph.Vertices));
            if (keepVertex[source])
            {
                Assert.Equal(
                    Distances(filtered.Dijkstra(source, e => e.Weight), filtered.Vertices),
                    Distances(filteredView.Dijkstra(source, e => e.Weight), filtered.Vertices));
            }
        }

        Assert.Equal(
            reversed.StronglyConnectedComponents().Components.Select(c => c.Order().ToArray()).OrderBy(c => c[0]),
            reversedView.StronglyConnectedComponents().Components.Select(c => c.Order().ToArray()).OrderBy(c => c[0]),
            new SequenceComparer());
        Assert.Equal(undirected.Bridges(), undirectedView.Bridges());
        Assert.Equal(undirected.ArticulationPoints(), undirectedView.ArticulationPoints());
    }

    private static int?[] Distances<TEdge>(ShortestPathResult<int, TEdge, int> result, IEnumerable<int> vertices)
        where TEdge : IEdge<int> =>
        [.. vertices.Select(v => result.TryGetDistance(v, out var d) ? d : (int?)null)];

    private sealed class SequenceComparer : IEqualityComparer<int[]>
    {
        public bool Equals(int[]? x, int[]? y) => x!.SequenceEqual(y!);

        public int GetHashCode(int[] obj) => obj.Length;
    }

    private sealed record Road(string Source, string Target, bool Open) : IEdge<string>;
}
