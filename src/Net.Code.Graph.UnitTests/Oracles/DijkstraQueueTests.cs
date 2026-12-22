using System.Numerics;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>Dijkstra on the radix heap against the same search on the 4-ary comparison heap it replaced.</summary>
public sealed class DijkstraQueueTests
{
    [Test]
    public async Task Both_queues_give_the_same_tree_and_settle_order()
    {
        for (var seed = 0; seed < 400; seed++)
        {
            var shape = GraphShape.Create(seed, maxVertices: 60);
            var graph = Graph.CreateDirected<int, WEdge<int>>();
            for (var v = 0; v < shape.VertexCount; v++)
            {
                graph.AddVertex(v);
            }

            graph.AddEdges(shape.Edges.Select((edge, i) => new WEdge<int>(edge.Source, edge.Target, edge.Weight, i)));
            var topology = Topology<int, WEdge<int>>.Of(graph);
            var target = seed % 3 == 0 ? shape.VertexCount - 1 : -1;

            await Compare(topology, target, edge => edge.Weight, seed);
            await Compare(topology, target, edge => (long)edge.Weight * int.MaxValue, seed);
            await Compare(topology, target, edge => edge.Weight / 7d, seed);
            await Compare(topology, target, edge => edge.Weight / 7f, seed);
        }
    }

    [Test]
    public async Task Decimal_weights_find_the_same_paths()
    {
        var graph = Graph.CreateUndirected<int, WEdge<int>>([new(0, 1, 2), new(1, 2, 2), new(0, 2, 5), new(2, 3, 1)]);

        await Assert.That(graph.Dijkstra(0, edge => (decimal)edge.Weight).PathTo(3)!.Vertices)
            .IsEquivalentTo(graph.Dijkstra(0, edge => (double)edge.Weight).PathTo(3)!.Vertices, CollectionOrdering.Matching);
    }

    private static async Task Compare<TCost>(Topology<int, WEdge<int>> topology, int target, Func<WEdge<int>, TCost> weight, int seed)
        where TCost : struct, INumber<TCost>
    {
        var weights = new SelectorWeights<WEdge<int>, TCost>(topology.Edges, weight);
        Func<int, TCost>? noHeuristic = null;
        var radix = ShortestPathCore.DijkstraWith(topology, 0, weights, target, noHeuristic, new RadixHeap<TCost>());
        var comparison = ShortestPathCore.DijkstraWith(topology, 0, weights, target, noHeuristic, new ComparisonQueue<TCost>(16));

        await Assert.That(radix.Found).IsEqualTo(comparison.Found);
        await Assert.That(radix.Cost.SequenceEqual(comparison.Cost)).IsTrue().Because($"seed {seed}");
        await Assert.That(radix.ParentEdge.SequenceEqual(comparison.ParentEdge)).IsTrue().Because($"seed {seed}");
        await Assert.That(radix.Final.SequenceEqual(comparison.Final)).IsTrue().Because($"seed {seed}");
        await Assert.That(radix.SettleOrder.Take(radix.SettledCount).SequenceEqual(comparison.SettleOrder.Take(comparison.SettledCount))).IsTrue().Because($"seed {seed}");
    }
}
