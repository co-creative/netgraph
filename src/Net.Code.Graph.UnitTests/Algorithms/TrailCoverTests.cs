using Net.Code.Graph.Algorithms.Eulerian;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class TrailCoverTests
{
    [Test]
    public async Task Random_covers_use_every_edge_once_with_the_fewest_trails()
    {
        for (var seed = 0; seed < 500; seed++)
        {
            var shape = GraphShape.Create(seed);
            var directed = Graph.CreateDirected<int, WEdge<int>>();
            var undirected = Graph.CreateUndirected<int, WEdge<int>>();
            for (var v = 0; v < shape.VertexCount; v++)
            {
                directed.AddVertex(v);
                undirected.AddVertex(v);
            }

            for (var i = 0; i < shape.Edges.Length; i++)
            {
                var edge = new WEdge<int>(shape.Edges[i].Source, shape.Edges[i].Target, 1, i);
                directed.AddEdge(edge);
                undirected.AddEdge(edge);
            }

            int directedFewest = 0, undirectedFewest = 0;
            foreach (var component in undirected.ConnectedComponents().Components.Select(component => component.ToHashSet()))
            {
                var edges = shape.Edges.Where(edge => component.Contains(edge.Source)).ToList();
                if (edges.Count > 0)
                {
                    int Out(int v) => edges.Count(edge => edge.Source == v);
                    int In(int v) => edges.Count(edge => edge.Target == v);
                    undirectedFewest += Math.Max(1, component.Count(v => (Out(v) + In(v)) % 2 != 0) / 2);
                    directedFewest += Math.Max(1, component.Sum(v => Math.Max(0, Out(v) - In(v))));
                }
            }

            await Check(directed.EulerianTrailCover(), shape.Edges.Length, directedFewest, followArrows: true, seed);
            await Check(undirected.EulerianTrailCover(), shape.Edges.Length, undirectedFewest, followArrows: false, seed);
            await Assert.That(directed.EulerianTrailCover().TrailCount <= 1).IsEqualTo(directed.HasEulerianPath()).Because($"seed {seed}");
            await Assert.That(undirected.EulerianTrailCover().TrailCount <= 1).IsEqualTo(undirected.HasEulerianPath()).Because($"seed {seed}");
        }
    }

    [Test]
    public async Task A_star_needs_a_trail_for_every_two_odd_vertices()
    {
        var star = Graph.CreateUndirected<string>([("hub", "a"), ("hub", "b"), ("hub", "c")]);

        var cover = star.EulerianTrailCover();

        await Assert.That(cover.TrailCount).IsEqualTo(2);
        await Assert.That(cover.Trails.Any(trail => trail.IsCircuit)).IsFalse();
    }

    [Test]
    public async Task A_circuit_is_one_trail_and_a_graph_without_edges_has_none()
    {
        var cycle = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);
        var trail = cycle.EulerianTrailCover().Trails.Single();
        await Assert.That(trail.IsCircuit).IsTrue();
        await Assert.That(string.Join(" ", trail.Vertices)).IsEqualTo("a b c a");

        var lonely = Graph.CreateUndirected<string>();
        await Assert.That(lonely.EulerianTrailCover().TrailCount).IsEqualTo(0);
        lonely.AddVertex("a");
        await Assert.That(lonely.EulerianTrailCover().TrailCount).IsEqualTo(0);
    }

    [Test]
    public async Task A_long_path_does_not_overflow_the_stack()
    {
        var path = Graph.CreateUndirected<int>([.. Enumerable.Range(0, 200_000).Select(i => (i, i + 1))]);

        await Assert.That(path.EulerianTrailCover().Trails.Single().Edges.Count).IsEqualTo(200_000);
    }

    private static async Task Check(EulerianTrailCoverResult<int, WEdge<int>> cover, int edgeCount, int fewest, bool followArrows, int seed)
    {
        var problem = "";
        foreach (var trail in cover.Trails)
        {
            if (trail.Edges.Count == 0 || trail.Vertices.Count != trail.Edges.Count + 1 || trail.IsCircuit != (trail.Vertices[0] == trail.Vertices[^1]))
            {
                problem = "shape";
            }

            for (var i = 0; i < trail.Edges.Count; i++)
            {
                var (edge, from, to) = (trail.Edges[i], trail.Vertices[i], trail.Vertices[i + 1]);
                if (!((edge.Source == from && edge.Target == to) || (!followArrows && edge.Source == to && edge.Target == from)))
                {
                    problem = $"edge {edge} does not join {from} and {to}";
                }
            }
        }

        await Assert.That(problem).IsEqualTo("").Because($"seed {seed}");
        await Assert.That(cover.Trails.SelectMany(trail => trail.Edges).Select(edge => edge.Id).Order().SequenceEqual(Enumerable.Range(0, edgeCount))).IsTrue().Because($"seed {seed}");
        await Assert.That(cover.TrailCount).IsEqualTo(fewest).Because($"seed {seed}");
    }
}
