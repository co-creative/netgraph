using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Views;

public sealed class GraphViewTests
{
    [Test]
    public async Task Reversed_swaps_out_and_in_edges_and_keeps_the_original_edge()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("a", "c")]);

        var reversed = graph.Reversed();

        await Assert.That(reversed.VertexCount).IsEqualTo(3);
        await Assert.That(reversed.EdgeCount).IsEqualTo(3);
        await Assert.That(reversed.OutEdges("c").Select(e => (e.Source, e.Target))).IsEquivalentTo([("c", "b"), ("c", "a")], CollectionOrdering.Matching);
        await Assert.That(reversed.InEdges("a").Select(e => (e.Source, e.Target))).IsEquivalentTo([("b", "a"), ("c", "a")], CollectionOrdering.Matching);
        await Assert.That(reversed.OutEdges("c").First().Original).IsEqualTo(new Edge<string>("b", "c"));
        await Assert.That(reversed.Graph).IsSameReferenceAs(graph);
    }

    [Test]
    public async Task Reversed_breadth_first_search_finds_what_depends_on_a_vertex()
    {
        var graph = Graph.CreateDirected<string>([("app", "lib"), ("lib", "core"), ("tool", "core"), ("core", "runtime")]);

        var dependents = graph.Reversed().BreadthFirst("core").VisitOrder;

        await Assert.That(dependents).IsEquivalentTo(["core", "lib", "tool", "app"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Views_follow_later_changes_to_the_graph()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);
        var reversed = graph.Reversed();
        var undirected = graph.AsUndirected();
        var subgraph = graph.Subgraph(vertexPredicate: v => v < 10);

        await Assert.That(reversed.EdgeCount).IsEqualTo(1);
        await Assert.That(reversed.ShortestPath(2, 1)).IsNotNull();

        graph.AddEdge((2, 3));
        graph.AddEdge((3, 42));
        graph.RemoveEdge((1, 2));

        await Assert.That(reversed.EdgeCount).IsEqualTo(2);
        await Assert.That(reversed.ShortestPath(2, 1)).IsNull();
        await Assert.That(reversed.ShortestPath(3, 2)).IsNotNull();
        await Assert.That(undirected.EdgeCount).IsEqualTo(2);
        await Assert.That(subgraph.Vertices).IsEquivalentTo([1, 2, 3], CollectionOrdering.Matching);
        await Assert.That(subgraph.Edges).IsEquivalentTo([new Edge<int>(2, 3)], CollectionOrdering.Matching);
        await Assert.That(subgraph.ContainsVertex(42)).IsFalse();
    }

    [Test]
    public async Task AsUndirected_connects_both_ways_and_matches_weak_components()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (3, 2), (4, 5), (6, 6)]);
        graph.AddVertex(7);

        var undirected = graph.AsUndirected();

        await Assert.That(undirected.VertexCount).IsEqualTo(7);
        await Assert.That(undirected.EdgeCount).IsEqualTo(4);
        await Assert.That(undirected.AdjacentEdges(2)).IsEquivalentTo([new Edge<int>(1, 2), new Edge<int>(3, 2)], CollectionOrdering.Matching);
        await Assert.That(undirected.AdjacentEdges(6)).IsEquivalentTo([new Edge<int>(6, 6)], CollectionOrdering.Matching);
        await Assert.That(undirected.ConnectedComponents().Components.Select(c => c.ToArray())).IsEquivalentTo(graph.WeaklyConnectedComponents().Components.Select(c => c.ToArray()), CollectionOrdering.Matching);
        await Assert.That(undirected.ShortestPath(1, 3)!.Vertices).IsEquivalentTo([1, 2, 3], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Subgraph_keeps_edges_whose_endpoints_and_edge_match()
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

        await Assert.That(open.Vertices).IsEquivalentTo(["a", "b", "c", "d"], CollectionOrdering.Matching);
        await Assert.That(open.EdgeCount).IsEqualTo(3);
        await Assert.That(open.ShortestPath("a", "c")!.Vertices).IsEquivalentTo(["a", "d", "c"], CollectionOrdering.Matching);
        await Assert.That(open.AdjacentEdges("x")).IsEmpty();
        await Assert.That(open.Graph).IsSameReferenceAs(graph);
    }

    [Test]
    public async Task Induced_subgraph_keeps_the_edges_between_the_given_vertices()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1), (3, 4)]);

        var triangle = graph.Subgraph([1, 2, 3, 99]);

        await Assert.That(triangle.Vertices).IsEquivalentTo([1, 2, 3], CollectionOrdering.Matching);
        await Assert.That(triangle.EdgeCount).IsEqualTo(3);
        await Assert.That(triangle.StronglyConnectedComponents().Components).HasSingleItem();
        await Assert.That(triangle.OutEdges(99)).IsEmpty();
    }

    [Test]
    public async Task Views_compose()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 4)]);

        var view = graph.Reversed().Subgraph(vertexPredicate: v => v != 4).AsUndirected();

        await Assert.That(view.Vertices).IsEquivalentTo([1, 2, 3], CollectionOrdering.Matching);
        await Assert.That(view.EdgeCount).IsEqualTo(2);
        await Assert.That(view.AdjacentEdges(3).Single().Original).IsEqualTo(new Edge<int>(2, 3));
    }

    [Test]
    public async Task Algorithms_that_read_through_the_interfaces_work_on_views()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1), (3, 4), (4, 5)]);

        var pageRank = graph.Subgraph(vertexPredicate: v => v <= 3).PageRank();
        var flow = graph.Reversed().EdmondsKarpMaxFlow(5, 1, _ => 1);

        await Assert.That(pageRank.Scores.Count).IsEqualTo(3);
        await Assert.That(flow.MaxFlow).IsEqualTo(1);
    }

    [Test]
    public void Views_reject_null_arguments()
    {
        IReadOnlyDirectedGraph<int, Edge<int>> missing = null!;
        var graph = Graph.CreateDirected<int>([(1, 2)]);

        Assert.ThrowsExactly<ArgumentNullException>(() => missing.Reversed());
        Assert.ThrowsExactly<ArgumentNullException>(() => missing.AsUndirected());
        Assert.ThrowsExactly<ArgumentNullException>(() => missing.Subgraph());
        Assert.ThrowsExactly<ArgumentNullException>(() => graph.Subgraph((IEnumerable<int>)null!));
    }

    public static List<int> Seeds() => [.. Enumerable.Range(0, 150)];

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Views_give_the_same_answers_as_the_graphs_they_stand_for(int seed)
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

        await Assert.That(filteredView.Vertices).IsEquivalentTo(filtered.Vertices, CollectionOrdering.Matching);
        await Assert.That(filteredView.Edges).IsEquivalentTo(filtered.Edges, CollectionOrdering.Matching);

        foreach (var source in graph.Vertices)
        {
            await Assert.That(Distances(reversedView.Dijkstra(source, e => e.Original.Weight), graph.Vertices)).IsEquivalentTo(Distances(reversed.Dijkstra(source, e => e.Weight), graph.Vertices), CollectionOrdering.Matching);
            await Assert.That(Distances(undirectedView.Dijkstra(source, e => e.Weight), graph.Vertices)).IsEquivalentTo(Distances(undirected.Dijkstra(source, e => e.Weight), graph.Vertices), CollectionOrdering.Matching);
            if (keepVertex[source])
            {
                await Assert.That(Distances(filteredView.Dijkstra(source, e => e.Weight), filtered.Vertices)).IsEquivalentTo(Distances(filtered.Dijkstra(source, e => e.Weight), filtered.Vertices), CollectionOrdering.Matching);
            }
        }
        await Assert.That(reversedView.StronglyConnectedComponents().Components.Select(c => c.Order().ToArray()).OrderBy(c => c[0])).IsEquivalentTo(reversed.StronglyConnectedComponents().Components.Select(c => c.Order().ToArray()).OrderBy(c => c[0]), new SequenceComparer(), CollectionOrdering.Matching);
        await Assert.That(undirectedView.Bridges()).IsEquivalentTo(undirected.Bridges(), CollectionOrdering.Matching);
        await Assert.That(undirectedView.ArticulationPoints()).IsEquivalentTo(undirected.ArticulationPoints(), CollectionOrdering.Matching);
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
