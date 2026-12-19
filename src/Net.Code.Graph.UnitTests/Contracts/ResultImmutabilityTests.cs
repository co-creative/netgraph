
namespace Net.Code.Graph.UnitTests.Contracts;

/// <summary>
/// Collections exposed by algorithm results must not be mutable through a cast to <c>T[]</c>, <see cref="IList{T}"/>,
/// <see cref="ICollection{T}"/> or <see cref="IDictionary{TKey, TValue}"/>.
/// </summary>
public sealed class ResultImmutabilityTests
{
    private readonly record struct Cost(string Source, string Target, int Value) : IEdge<string>;

    [Fact]
    public void Shortest_path_results_cannot_be_mutated_through_a_cast()
    {
        var graph = Graph.CreateDirected<string, Cost>([new("a", "b", 1), new("b", "c", 2), new("c", "a", 3)]);

        var path = graph.ShortestPath("a", "c", e => e.Value)!;
        AssertReadOnly(path.Vertices);
        AssertReadOnly(path.Edges);

        var allPairs = graph.FloydWarshall(e => e.Value);
        AssertReadOnly(allPairs.Vertices);
        AssertReadOnly(allPairs.PathBetween("a", "c")!);
        Assert.True(allPairs.TryGetPath("a", "c", out var allPairsPath));
        AssertReadOnly(allPairsPath);

        var negative = Graph.CreateDirected<string, Cost>([new("a", "b", 1), new("b", "a", -2)]);
        AssertReadOnly(negative.BellmanFord("a", e => e.Value).NegativeCycleVertices);
        AssertReadOnly(negative.BellmanFord("a", e => e.Value).NegativeCycle);
        AssertReadOnly(negative.FloydWarshall(e => e.Value).NegativeCycle);
    }

    [Fact]
    public void Implicit_search_path_cannot_be_mutated_through_a_cast()
    {
        var result = Search.BreadthFirst(0, n => n < 3 ? new[] { n + 1 } : [], n => n == 3);

        AssertReadOnly(result.Path);
        AssertReadOnly(result.PathTo(2)!);
        Assert.Equal([0, 1, 2, 3], result.Path);
    }

    [Fact]
    public void Directed_structure_and_traversal_results_cannot_be_mutated_through_a_cast()
    {
        var cyclic = Graph.CreateDirected<string>([("a", "b"), ("b", "a"), ("b", "c")]);
        var dag = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);

        AssertReadOnly(dag.TopologicalSort().Order);
        AssertReadOnly(cyclic.TopologicalSort().CycleVertices);
        AssertReadOnly(cyclic.TopologicalSort().Cycle);
        var components = cyclic.StronglyConnectedComponents();
        AssertReadOnly(components.Components);
        Assert.All(components.Components, AssertReadOnly);
        AssertReadOnly(cyclic.BreadthFirst("a").VisitOrder);
        AssertReadOnly(cyclic.DepthFirst("a").VisitOrder);
        AssertReadOnly(cyclic.InDegrees());
        AssertReadOnly(cyclic.OutDegrees());
        AssertReadOnly(cyclic.PageRank().Scores);

        var centrality = cyclic.CentralityMetrics();
        AssertReadOnly(centrality.Closeness);
        AssertReadOnly(centrality.Betweenness);

        var metrics = dag.DistanceMetrics(_ => 1d);
        AssertReadOnly(metrics.Eccentricities);
        AssertReadOnly(metrics.Centers);

        var flow = Graph.CreateDirected<string>([("s", "a"), ("a", "t")]).EdmondsKarpMaxFlow("s", "t", _ => 1d);
        AssertReadOnly(flow.EdgeFlows);
        AssertReadOnly(flow.MinCutEdges);
        AssertReadOnly(flow.SourcePartition);
        AssertReadOnly(flow.SinkPartition);
    }

    [Fact]
    public void Undirected_results_cannot_be_mutated_through_a_cast()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);

        var forest = graph.KruskalMinimumSpanningForest(_ => 1);
        AssertReadOnly(forest.Edges);
        AssertReadOnly(graph.PrimMinimumSpanningForest(_ => 1).Edges);

        var connectivity = graph.AnalyzeConnectivity();
        AssertReadOnly(connectivity.ArticulationPoints);
        AssertReadOnly(connectivity.Bridges);
        AssertReadOnly(graph.ArticulationPoints());
        AssertReadOnly(graph.Bridges());

        var euler = graph.EulerianTraversal();
        AssertReadOnly(euler.VertexPath);
        AssertReadOnly(euler.EdgePath);

        var matching = graph.GreedyMaximalMatching();
        AssertReadOnly(matching.Edges);
        AssertReadOnly(matching.MatchedVertices);

        AssertReadOnly(graph.GreedyColoring().Colors);
        AssertReadOnly(graph.HopcroftKarpMaximumBipartiteMatching(v => v == "b").VertexCover!);
        AssertReadOnly(graph.Bipartition().Left);
        AssertReadOnly(graph.Bipartition().Right);
        AssertReadOnly(Graph.CreateUndirected<string>([("a", "a")]).Bipartition().OddCycle);
        var assignment = Assignment.Hungarian(new[,] { { 1, 2 }, { 3, 4 } });
        AssertReadOnly(assignment.RowPotentials);
        AssertReadOnly(assignment.ColumnPotentials);
        AssertReadOnly(graph.Degrees());

        var relabelled = Graph.CreateUndirected<string>([("x", "y"), ("y", "z")]);
        AssertReadOnly(graph.FindIsomorphism(relabelled).Mapping);
        AssertReadOnly(graph.FindSubgraphIsomorphisms(relabelled).First());
    }

    private static void AssertReadOnly<T>(IReadOnlyCollection<T> items)
    {
        Assert.NotEmpty(items);
        Assert.False(items is T[], "The result exposes its array.");
        if (items is IList<T> list)
        {
            Assert.True(list.IsReadOnly, "The result exposes a mutable list.");
            Assert.Throws<NotSupportedException>(() => list[0] = list[0]);
        }

        if (items is ICollection<T> collection)
        {
            Assert.True(collection.IsReadOnly, "The result exposes a mutable collection.");
            Assert.Throws<NotSupportedException>(() => collection.Add(items.First()));
        }
    }

    private static void AssertReadOnly<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> items)
    {
        Assert.NotEmpty(items);
        if (items is IDictionary<TKey, TValue> dictionary)
        {
            Assert.True(dictionary.IsReadOnly, "The result exposes a mutable dictionary.");
            Assert.Throws<NotSupportedException>(() => dictionary.Clear());
        }
    }
}
