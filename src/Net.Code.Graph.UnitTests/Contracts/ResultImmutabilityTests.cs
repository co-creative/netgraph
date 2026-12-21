namespace Net.Code.Graph.UnitTests.Contracts;

/// <summary>
/// Collections exposed by algorithm results must not be mutable through a cast to <c>T[]</c>, <see cref="IList{T}"/>,
/// <see cref="ICollection{T}"/> or <see cref="IDictionary{TKey, TValue}"/>.
/// </summary>
public sealed class ResultImmutabilityTests
{
    private readonly record struct Cost(string Source, string Target, int Value) : IEdge<string>;

    [Test]
    public async Task Shortest_path_results_cannot_be_mutated_through_a_cast()
    {
        var graph = Graph.CreateDirected<string, Cost>([new("a", "b", 1), new("b", "c", 2), new("c", "a", 3)]);

        var path = graph.ShortestPath("a", "c", e => e.Value)!;
        await AssertReadOnly(path.Vertices);
        await AssertReadOnly(path.Edges);

        var allPairs = graph.FloydWarshall(e => e.Value);
        await AssertReadOnly(allPairs.Vertices);
        await AssertReadOnly(allPairs.PathBetween("a", "c")!);
        await Assert.That(allPairs.TryGetPath("a", "c", out var allPairsPath)).IsTrue();
        await AssertReadOnly(allPairsPath!);

        var negative = Graph.CreateDirected<string, Cost>([new("a", "b", 1), new("b", "a", -2)]);
        await AssertReadOnly(negative.BellmanFord("a", e => e.Value).NegativeCycleVertices);
        await AssertReadOnly(negative.BellmanFord("a", e => e.Value).NegativeCycle);
        await AssertReadOnly(negative.FloydWarshall(e => e.Value).NegativeCycle);
    }

    [Test]
    public async Task Implicit_search_path_cannot_be_mutated_through_a_cast()
    {
        var result = Search.BreadthFirst(0, n => n < 3 ? new[] { n + 1 } : [], n => n == 3);

        await AssertReadOnly(result.Path);
        await AssertReadOnly(result.PathTo(2)!);
        await Assert.That(result.Path).IsEquivalentTo([0, 1, 2, 3], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Directed_structure_and_traversal_results_cannot_be_mutated_through_a_cast()
    {
        var cyclic = Graph.CreateDirected<string>([("a", "b"), ("b", "a"), ("b", "c")]);
        var dag = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]);

        await AssertReadOnly(dag.TopologicalSort().Order);
        await AssertReadOnly(cyclic.TopologicalSort().CycleVertices);
        await AssertReadOnly(cyclic.TopologicalSort().Cycle);
        var components = cyclic.StronglyConnectedComponents();
        await AssertReadOnly(components.Components);
        foreach (var item in components.Components)
        {
            await AssertReadOnly(item);
        }
        await AssertReadOnly(cyclic.BreadthFirst("a").VisitOrder);
        await AssertReadOnly(cyclic.DepthFirst("a").VisitOrder);
        await AssertReadOnly(cyclic.InDegrees());
        await AssertReadOnly(cyclic.OutDegrees());
        await AssertReadOnly(cyclic.PageRank().Scores);

        var centrality = cyclic.CentralityMetrics();
        await AssertReadOnly(centrality.Closeness);
        await AssertReadOnly(centrality.Betweenness);

        var metrics = dag.DistanceMetrics(_ => 1d);
        await AssertReadOnly(metrics.Eccentricities);
        await AssertReadOnly(metrics.Centers);

        var flow = Graph.CreateDirected<string>([("s", "a"), ("a", "t")]).EdmondsKarpMaxFlow("s", "t", _ => 1d);
        await AssertReadOnly(flow.EdgeFlows);
        await AssertReadOnly(flow.MinCutEdges);
        await AssertReadOnly(flow.SourcePartition);
        await AssertReadOnly(flow.SinkPartition);
    }

    [Test]
    public async Task Undirected_results_cannot_be_mutated_through_a_cast()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b"), ("b", "c")]);

        var forest = graph.KruskalMinimumSpanningForest(_ => 1);
        await AssertReadOnly(forest.Edges);
        await AssertReadOnly(graph.PrimMinimumSpanningForest(_ => 1).Edges);

        var connectivity = graph.AnalyzeConnectivity();
        await AssertReadOnly(connectivity.ArticulationPoints);
        await AssertReadOnly(connectivity.Bridges);
        await AssertReadOnly(graph.ArticulationPoints());
        await AssertReadOnly(graph.Bridges());

        var euler = graph.EulerianTraversal();
        await AssertReadOnly(euler.VertexPath);
        await AssertReadOnly(euler.EdgePath);

        var matching = graph.GreedyMaximalMatching();
        await AssertReadOnly(matching.Edges);
        await AssertReadOnly(matching.MatchedVertices);

        await AssertReadOnly(graph.GreedyColoring().Colors);
        await AssertReadOnly(graph.HopcroftKarpMaximumBipartiteMatching(v => v == "b").VertexCover!);
        await AssertReadOnly(graph.Bipartition().Left);
        await AssertReadOnly(graph.Bipartition().Right);
        await AssertReadOnly(Graph.CreateUndirected<string>([("a", "a")]).Bipartition().OddCycle);
        var assignment = Assignment.Hungarian(new[,] { { 1, 2 }, { 3, 4 } });
        await AssertReadOnly(assignment.RowPotentials);
        await AssertReadOnly(assignment.ColumnPotentials);
        await AssertReadOnly(graph.Degrees());

        var relabelled = Graph.CreateUndirected<string>([("x", "y"), ("y", "z")]);
        await AssertReadOnly(graph.FindIsomorphism(relabelled).Mapping);
        await AssertReadOnly(graph.FindSubgraphIsomorphisms(relabelled).First());
    }

    private static async Task AssertReadOnly<T>(IReadOnlyCollection<T> items)
    {
        await Assert.That(items).IsNotEmpty();
        await Assert.That(items is T[]).IsFalse().Because("The result exposes its array.");
        if (items is IList<T> list)
        {
            await Assert.That(list.IsReadOnly).IsTrue().Because("The result exposes a mutable list.");
            Assert.ThrowsExactly<NotSupportedException>(() => list[0] = list[0]);
        }

        if (items is ICollection<T> collection)
        {
            await Assert.That(collection.IsReadOnly).IsTrue().Because("The result exposes a mutable collection.");
            Assert.ThrowsExactly<NotSupportedException>(() => collection.Add(items.First()));
        }
    }

    private static async Task AssertReadOnly<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> items)
        where TKey : notnull
    {
        await Assert.That(items).IsNotEmpty();
        if (items is IDictionary<TKey, TValue> dictionary)
        {
            await Assert.That(dictionary.IsReadOnly).IsTrue().Because("The result exposes a mutable dictionary.");
            Assert.ThrowsExactly<NotSupportedException>(() => dictionary.Clear());
        }
    }
}
