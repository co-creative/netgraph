using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class DirectedEulerianTests
{
    private sealed record Street(string Source, string Target, string Name) : IEdge<string>;

    [Test]
    public async Task Balanced_connected_graph_has_a_circuit_from_the_first_vertex()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("a", "d"), ("d", "a")]);

        var result = graph.EulerianTraversal();

        await Assert.That(result.HasEulerianPath).IsTrue();
        await Assert.That(result.HasEulerianCircuit).IsTrue();
        await Assert.That(result.VertexPath).IsEquivalentTo(["a", "b", "c", "a", "d", "a"], CollectionOrdering.Matching);
        await AssertValidTrail(graph, result);
    }

    [Test]
    public async Task One_extra_out_edge_and_one_extra_in_edge_give_a_trail_from_start_to_end()
    {
        var graph = Graph.CreateDirected<string>([("b", "c"), ("a", "b"), ("c", "a"), ("a", "c")]);

        var result = graph.EulerianTraversal();

        await Assert.That(result.HasEulerianPath).IsTrue();
        await Assert.That(result.HasEulerianCircuit).IsFalse();
        await Assert.That(result.VertexPath[0]).IsEqualTo("a");
        await Assert.That(result.VertexPath[^1]).IsEqualTo("c");
        await AssertValidTrail(graph, result);
    }

    [Test]
    public async Task Edge_directions_matter()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("c", "b")]);

        var result = graph.EulerianTraversal();

        await Assert.That(result.HasEulerianPath).IsFalse();
        await Assert.That(result.HasEulerianCircuit).IsFalse();
        await Assert.That(result.VertexPath).IsEmpty();
        await Assert.That(result.EdgePath).IsEmpty();
        await Assert.That(graph.HasEulerianPath()).IsFalse();
    }

    [Test]
    public async Task Disconnected_edges_have_no_trail()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (3, 4), (4, 3)]);

        await Assert.That(graph.HasEulerianPath()).IsFalse();
        await Assert.That(graph.HasEulerianCircuit()).IsFalse();
    }

    [Test]
    public async Task Isolated_vertices_are_ignored_and_self_loops_count()
    {
        var graph = Graph.CreateDirected<int>();
        graph.AddVertex(0);
        graph.AddEdge((1, 1));
        graph.AddEdge((1, 2));
        graph.AddEdge((2, 1));

        var result = graph.EulerianTraversal();

        await Assert.That(result.HasEulerianCircuit).IsTrue();
        await Assert.That(result.VertexPath).IsEquivalentTo([1, 1, 2, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Graph_without_edges_has_a_circuit_of_length_zero()
    {
        var graph = Graph.CreateDirected<int>();
        await Assert.That(graph.HasEulerianCircuit()).IsTrue();
        await Assert.That(graph.EulerianTraversal().VertexPath).IsEmpty();

        graph.AddVertex(7);
        var result = graph.EulerianTraversal();
        await Assert.That(result.HasEulerianPath).IsTrue();
        await Assert.That(result.VertexPath).IsEquivalentTo([7], CollectionOrdering.Matching);
        await Assert.That(result.EdgePath).IsEmpty();
    }

    [Test]
    public async Task Edge_path_holds_the_original_edges()
    {
        var graph = Graph.CreateDirected<string, Street>([new("a", "b", "Main"), new("b", "a", "High"), new("a", "b", "Side"), new("b", "a", "Back")]);

        var result = graph.EulerianTraversal();

        await Assert.That(result.EdgePath.Select(street => street.Name)).IsEquivalentTo(["Main", "High", "Side", "Back"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Long_cycle_does_not_overflow_the_stack()
    {
        const int length = 200_000;
        var graph = Graph.CreateDirected<int>([.. Enumerable.Range(0, length).Select(i => new Edge<int>(i, (i + 1) % length))]);

        var result = graph.EulerianTraversal();

        await Assert.That(result.HasEulerianCircuit).IsTrue();
        await Assert.That(result.VertexPath.Count).IsEqualTo(length + 1);
    }

    [Test]
    public async Task Null_graph_throws_and_the_facade_exposes_the_methods()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).EulerianTraversal());

        var structure = Graph.CreateDirected<int>([(1, 2), (2, 1)]).Algorithms().Structure();
        await Assert.That(structure.EulerianTraversal().HasEulerianCircuit).IsTrue();
        await Assert.That(structure.HasEulerianPath()).IsTrue();
        await Assert.That(structure.HasEulerianCircuit()).IsTrue();
    }

    [Test]
    public async Task Works_with_class_vertices_and_a_comparer()
    {
        var graph = Graph.CreateDirected<Node>(NodeNameComparer.Instance);
        graph.AddEdge((new Node("a"), new Node("B")));
        graph.AddEdge((new Node("b"), new Node("A")));

        await Assert.That(graph.HasEulerianCircuit()).IsTrue();
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 400; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Agrees_with_an_exhaustive_search(int seed)
    {
        var random = new Random(seed);
        var vertexCount = random.Next(1, 6);
        var graph = Graph.CreateDirected<int>();
        for (var v = 0; v < random.Next(0, 2); v++)
        {
            graph.AddVertex(random.Next(vertexCount));
        }

        if (random.Next(2) == 0)
        {
            // A random closed or open walk, so that half of the graphs have a trail.
            var at = random.Next(vertexCount);
            for (var i = random.Next(1, 9); i > 0; i--)
            {
                var next = random.Next(vertexCount);
                graph.AddEdge((at, next));
                at = next;
            }
        }
        else
        {
            for (var i = random.Next(0, 8); i > 0; i--)
            {
                graph.AddEdge((random.Next(vertexCount), random.Next(vertexCount)));
            }
        }

        var result = graph.EulerianTraversal();
        var (path, circuit) = BruteForce(graph);

        await Assert.That(result.HasEulerianPath).IsEqualTo(path);
        await Assert.That(result.HasEulerianCircuit).IsEqualTo(circuit);
        if (result.HasEulerianPath)
        {
            await AssertValidTrail(graph, result);
        }
    }

    private static async Task AssertValidTrail<TVertex, TEdge>(
        DirectedAdjacencyGraph<TVertex, TEdge> graph, EulerianTraversalResult<TVertex, TEdge> result)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        await Assert.That(result.EdgePath.Count).IsEqualTo(graph.EdgeCount);
        await Assert.That(result.VertexPath.Count).IsEqualTo(graph.VertexCount == 0 ? 0 : result.EdgePath.Count + 1);
        for (var i = 0; i < result.EdgePath.Count; i++)
        {
            await Assert.That(graph.VertexComparer.Equals(result.VertexPath[i], result.EdgePath[i].Source)).IsTrue();
            await Assert.That(graph.VertexComparer.Equals(result.VertexPath[i + 1], result.EdgePath[i].Target)).IsTrue();
        }

        await Assert.That(result.EdgePath.GroupBy(edge => (edge.Source, edge.Target)).Select(group => (group.Key, group.Count())).OrderBy(x => x.ToString())).IsEquivalentTo(graph.Edges.GroupBy(edge => (edge.Source, edge.Target)).Select(group => (group.Key, group.Count())).OrderBy(x => x.ToString()), CollectionOrdering.Matching);
        if (result.HasEulerianCircuit && result.VertexPath.Count > 0)
        {
            await Assert.That(graph.VertexComparer.Equals(result.VertexPath[0], result.VertexPath[^1])).IsTrue();
        }
    }

    /// <summary>Tries every walk that uses each edge once, from every vertex.</summary>
    private static (bool Path, bool Circuit) BruteForce(DirectedAdjacencyGraph<int, Edge<int>> graph)
    {
        var edges = graph.Edges.ToArray();
        if (edges.Length == 0)
        {
            return (true, true);
        }

        var used = new bool[edges.Length];
        bool path = false, circuit = false;
        foreach (var start in graph.Vertices)
        {
            Walk(start, start, 0);
        }

        return (path, circuit);

        void Walk(int start, int at, int count)
        {
            if (count == edges.Length)
            {
                path = true;
                circuit |= at == start;
                return;
            }

            for (var e = 0; e < edges.Length; e++)
            {
                if (!used[e] && edges[e].Source == at)
                {
                    used[e] = true;
                    Walk(start, edges[e].Target, count + 1);
                    used[e] = false;
                }
            }
        }
    }
}
