using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class RandomSpanningTreeTests
{
    [Test]
    public async Task Every_spanning_tree_of_a_complete_graph_is_equally_likely()
    {
        var graph = Graph.CreateUndirected<int>([(0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3)]);
        const int Draws = 16_000;

        var counts = Enumerable.Range(0, Draws)
            .Select(seed => string.Join(' ', graph.RandomSpanningForest(seed: seed).Edges.Select(edge => $"{edge.Source}{edge.Target}").Order()))
            .CountBy(tree => tree).ToDictionary();

        await Assert.That(counts.Count).IsEqualTo(16);
        await Assert.That(counts.Values.Sum(count => Math.Pow(count - (Draws / 16d), 2) / (Draws / 16d))).IsLessThan(37.7); // chi-squared, 15 degrees, p = 0.001
    }

    [Test]
    public async Task Weights_multiply_along_the_tree()
    {
        // The three trees of a triangle with weights 1, 2 and 3 have the products 2, 3 and 6.
        var graph = Graph.CreateUndirected<int, WEdge<int>>([new(0, 1, 1), new(1, 2, 2), new(2, 0, 3)]);
        const int Draws = 11_000;

        var missing = Enumerable.Range(0, Draws)
            .CountBy(seed => 6 - graph.RandomSpanningForest(edge => edge.Weight, seed).Edges.Sum(edge => edge.Weight)).ToDictionary();

        await Assert.That(missing[3] / (double)Draws).IsBetween(0.16, 0.20); // 2 / 11
        await Assert.That(missing[2] / (double)Draws).IsBetween(0.25, 0.295); // 3 / 11
        await Assert.That(missing[1] / (double)Draws).IsBetween(0.525, 0.565); // 6 / 11
    }

    [Test]
    public async Task Forests_span_every_component_without_cycles()
    {
        for (var seed = 0; seed < 300; seed++)
        {
            var shape = GraphShape.Create(seed);
            var graph = Graph.CreateUndirected<int, WEdge<int>>();
            for (var v = 0; v < shape.VertexCount; v++)
            {
                graph.AddVertex(v);
            }

            graph.AddEdges(shape.Edges.Select((edge, i) => new WEdge<int>(edge.Source, edge.Target, edge.Weight, i)));

            foreach (var weighted in new[] { false, true })
            {
                var usable = Graph.CreateUndirected<int, WEdge<int>>();
                var tree = Graph.CreateUndirected<int, WEdge<int>>();
                foreach (var v in graph.Vertices)
                {
                    usable.AddVertex(v);
                    tree.AddVertex(v);
                }

                usable.AddEdges(graph.Edges.Where(edge => !weighted || edge.Weight > 0));
                var forest = graph.RandomSpanningForest(weighted ? edge => edge.Weight : null, seed);
                tree.AddEdges(forest.Edges);

                await Assert.That(forest.Edges.All(edge => !weighted || edge.Weight > 0)).IsTrue();
                await Assert.That(forest.ComponentCount).IsEqualTo(usable.ConnectedComponents().Components.Count);
                await Assert.That(tree.ConnectedComponents().Components.Count).IsEqualTo(forest.ComponentCount).Because($"seed {seed}");
            }
        }
    }

    [Test]
    public async Task A_directed_tree_leads_every_vertex_to_the_root()
    {
        var graph = Graph.CreateDirected<int>([.. from a in Enumerable.Range(0, 30) from b in new[] { (a + 1) % 30, (a * 7) % 30, (a + 11) % 30 } select (a, b)]);

        var tree = graph.RandomSpanningTree(4, seed: 3);

        await Assert.That(tree.IsSpanningTree).IsTrue();
        await Assert.That(tree.Edges.Select(edge => edge.Source).Order()).IsEquivalentTo(Enumerable.Range(0, 30).Where(v => v != 4), CollectionOrdering.Matching);
        var back = Graph.CreateDirected<int>([.. tree.Edges.Select(edge => (edge.Target, edge.Source))]);
        await Assert.That(back.BreadthFirst(4).VisitOrder.Count).IsEqualTo(30);
        await Assert.That(graph.RandomSpanningTree(4, seed: 3).Edges).IsEquivalentTo(tree.Edges, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Impossible_trees_and_bad_weights_throw()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("a", "c")]);

        await Assert.That(() => graph.RandomSpanningTree("b")).Throws<InvalidOperationException>();
        await Assert.That(() => graph.RandomSpanningTree("x")).Throws<ArgumentException>();
        var pair = Graph.CreateUndirected<string>([("a", "b"), ("a", "b")]);
        await Assert.That(() => pair.RandomSpanningForest(_ => double.NaN)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => pair.RandomSpanningForest(_ => double.MaxValue)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => pair.RandomSpanningForest(cancellationToken: new CancellationToken(true))).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Weights_lost_in_rounding_do_not_hang_the_search()
    {
        var graph = Graph.CreateUndirected<int, WEdge<int>>([new(0, 1, 1), new(1, 2, 0), new(1, 3, 1), new(3, 1, 1)]);

        var forest = graph.RandomSpanningForest(edge => edge.Weight == 0 ? 1e-300 : 1e10, seed: 1);

        await Assert.That(forest.Edges.Count).IsBetween(2, 3);
    }
}
