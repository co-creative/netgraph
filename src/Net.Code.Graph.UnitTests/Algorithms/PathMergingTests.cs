using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class PathMergingTests
{
    [Test]
    public async Task Weak_condensation_has_the_weak_components_and_no_edges()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("c", "d"), ("d", "c")]);

        var condensation = graph.Condensation(ComponentKind.Weak);

        await Assert.That(condensation.Components.Select(component => string.Join(",", component))).IsEquivalentTo(["a,b", "c,d"], CollectionOrdering.Matching);
        await Assert.That((condensation.Graph.VertexCount, condensation.Graph.EdgeCount)).IsEqualTo((2, 0));
        await Assert.That(condensation.GetComponentIndex("d")).IsEqualTo(1);
        await Assert.That(graph.Condensation(ComponentKind.Strong).ComponentCount).IsEqualTo(graph.Condensation().ComponentCount);
        await Assert.That(() => graph.Condensation((ComponentKind)7)).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Arguments("ad", "ab bc cd", "ad:ab,bc,cd")]
    [Arguments("ad", "ab ac bd cd", "ad:ab,bd ad:ac,cd")]
    [Arguments("a", "ab ba", "aa:ab,ba")]
    [Arguments("ab", "aa ab", "aa:aa ab:ab")]
    [Arguments("ad", "ab bb bd", "ad:ab,bd")]
    [Arguments("a", "ab bc", "")]
    [Arguments("ad", "ab bc cb cd bd", "ad:ab,bc,cd ad:ab,bd")]
    [Arguments("", "ab bc", "")]
    [Arguments("abc", "ab bc", "ab:ab bc:bc")]
    public async Task Paths_through_hidden_vertices_become_edges(string kept, string edges, string expected)
    {
        var graph = Graph.CreateDirected<char>([.. edges.Split(' ').Select(edge => (edge[0], edge[1]))]);

        var merged = graph.MergePaths(kept.Contains);

        await Assert.That(string.Join(' ', merged.Edges.Select(edge => $"{edge.Source}{edge.Target}:{string.Join(',', edge.Edges.Select(e => $"{e.Source}{e.Target}"))}"))).IsEqualTo(expected);
        await Assert.That(string.Concat(merged.Vertices)).IsEqualTo(kept);
    }

    [Test]
    public async Task Merged_paths_match_a_recursive_search()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var shape = GraphShape.Create(seed, maxVertices: 9);
            var graph = Graph.CreateDirected<int, WEdge<int>>();
            for (var v = 0; v < shape.VertexCount; v++)
            {
                graph.AddVertex(v);
            }

            for (var i = 0; i < shape.Edges.Length; i++)
            {
                graph.AddEdge(new WEdge<int>(shape.Edges[i].Source, shape.Edges[i].Target, 1, i));
            }

            var expected = new List<string>();
            void Extend(int start, int at, List<int> ids, HashSet<int> inner)
            {
                foreach (var edge in graph.OutEdges(at))
                {
                    if (edge.Target % 3 == 0)
                    {
                        expected.Add($"{start}>{edge.Target}:{string.Join(',', ids.Append(edge.Id))}");
                    }
                    else if (inner.Add(edge.Target))
                    {
                        Extend(start, edge.Target, [.. ids, edge.Id], inner);
                        inner.Remove(edge.Target);
                    }
                }
            }

            foreach (var v in graph.Vertices.Where(v => v % 3 == 0))
            {
                Extend(v, v, [], []);
            }

            var actual = graph.MergePaths(v => v % 3 == 0).Edges.Select(edge => $"{edge.Source}>{edge.Target}:{string.Join(',', edge.Edges.Select(e => e.Id))}");
            await Assert.That(actual).IsEquivalentTo(expected).Because($"seed {seed}");
        }
    }

    [Test]
    public async Task Merging_keeps_the_vertex_comparer_and_can_be_cancelled()
    {
        var graph = new DirectedAdjacencyGraph<string, Edge<string>>(StringComparer.OrdinalIgnoreCase);
        graph.AddVertex("A");
        await Assert.That(graph.MergePaths(_ => true).ContainsVertex("a")).IsTrue();

        // A complete graph of 14 hidden vertices has billions of paths.
        var dense = Graph.CreateDirected<int>([.. from a in Enumerable.Range(0, 16) from b in Enumerable.Range(0, 16) where a != b select (a, b)]);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.That(() => dense.MergePaths(v => v is 0 or 15, cancellation.Token)).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task A_merged_edge_describes_itself()
    {
        var edge = Graph.CreateDirected<string>([("a", "b"), ("b", "c")]).MergePaths(v => v != "b").Edges.Single();

        await Assert.That(edge.ToString()).IsEqualTo("a -> c (2 edges)");
    }
}
