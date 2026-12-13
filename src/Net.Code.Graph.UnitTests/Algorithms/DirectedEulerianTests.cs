using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.UnitTests.Oracles;

namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class DirectedEulerianTests
{
    private sealed record Street(string Source, string Target, string Name) : IEdge<string>;

    [Fact]
    public void Balanced_connected_graph_has_a_circuit_from_the_first_vertex()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("b", "c"), ("c", "a"), ("a", "d"), ("d", "a")]);

        var result = graph.EulerianTraversal();

        Assert.True(result.HasEulerianPath);
        Assert.True(result.HasEulerianCircuit);
        Assert.Equal(["a", "b", "c", "a", "d", "a"], result.VertexPath);
        AssertValidTrail(graph, result);
    }

    [Fact]
    public void One_extra_out_edge_and_one_extra_in_edge_give_a_trail_from_start_to_end()
    {
        var graph = Graph.CreateDirected<string>([("b", "c"), ("a", "b"), ("c", "a"), ("a", "c")]);

        var result = graph.EulerianTraversal();

        Assert.True(result.HasEulerianPath);
        Assert.False(result.HasEulerianCircuit);
        Assert.Equal("a", result.VertexPath[0]);
        Assert.Equal("c", result.VertexPath[^1]);
        AssertValidTrail(graph, result);
    }

    [Fact]
    public void Edge_directions_matter()
    {
        var graph = Graph.CreateDirected<string>([("a", "b"), ("c", "b")]);

        var result = graph.EulerianTraversal();

        Assert.False(result.HasEulerianPath);
        Assert.False(result.HasEulerianCircuit);
        Assert.Empty(result.VertexPath);
        Assert.Empty(result.EdgePath);
        Assert.False(graph.HasEulerianPath());
    }

    [Fact]
    public void Disconnected_edges_have_no_trail()
    {
        var graph = Graph.CreateDirected<int>([(1, 2), (2, 1), (3, 4), (4, 3)]);

        Assert.False(graph.HasEulerianPath());
        Assert.False(graph.HasEulerianCircuit());
    }

    [Fact]
    public void Isolated_vertices_are_ignored_and_self_loops_count()
    {
        var graph = Graph.CreateDirected<int>();
        graph.AddVertex(0);
        graph.AddEdge((1, 1));
        graph.AddEdge((1, 2));
        graph.AddEdge((2, 1));

        var result = graph.EulerianTraversal();

        Assert.True(result.HasEulerianCircuit);
        Assert.Equal([1, 1, 2, 1], result.VertexPath);
    }

    [Fact]
    public void Graph_without_edges_has_a_circuit_of_length_zero()
    {
        var graph = Graph.CreateDirected<int>();
        Assert.True(graph.HasEulerianCircuit());
        Assert.Empty(graph.EulerianTraversal().VertexPath);

        graph.AddVertex(7);
        var result = graph.EulerianTraversal();
        Assert.True(result.HasEulerianPath);
        Assert.Equal([7], result.VertexPath);
        Assert.Empty(result.EdgePath);
    }

    [Fact]
    public void Edge_path_holds_the_original_edges()
    {
        var graph = Graph.CreateDirected<string, Street>([new("a", "b", "Main"), new("b", "a", "High"), new("a", "b", "Side"), new("b", "a", "Back")]);

        var result = graph.EulerianTraversal();

        Assert.Equal(["Main", "High", "Side", "Back"], result.EdgePath.Select(street => street.Name));
    }

    [Fact]
    public void Long_cycle_does_not_overflow_the_stack()
    {
        const int length = 200_000;
        var graph = Graph.CreateDirected<int>([.. Enumerable.Range(0, length).Select(i => new Edge<int>(i, (i + 1) % length))]);

        var result = graph.EulerianTraversal();

        Assert.True(result.HasEulerianCircuit);
        Assert.Equal(length + 1, result.VertexPath.Count);
    }

    [Fact]
    public void Null_graph_throws_and_the_facade_exposes_the_methods()
    {
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyDirectedGraph<int, Edge<int>>)null!).EulerianTraversal());

        var structure = Graph.CreateDirected<int>([(1, 2), (2, 1)]).Algorithms().Structure();
        Assert.True(structure.EulerianTraversal().HasEulerianCircuit);
        Assert.True(structure.HasEulerianPath());
        Assert.True(structure.HasEulerianCircuit());
    }

    [Fact]
    public void Works_with_class_vertices_and_a_comparer()
    {
        var graph = Graph.CreateDirected<Node>(NodeNameComparer.Instance);
        graph.AddEdge((new Node("a"), new Node("B")));
        graph.AddEdge((new Node("b"), new Node("A")));

        Assert.True(graph.HasEulerianCircuit());
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 400; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Agrees_with_an_exhaustive_search(int seed)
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

        Assert.Equal(path, result.HasEulerianPath);
        Assert.Equal(circuit, result.HasEulerianCircuit);
        if (result.HasEulerianPath)
        {
            AssertValidTrail(graph, result);
        }
    }

    private static void AssertValidTrail<TVertex, TEdge>(
        DirectedAdjacencyGraph<TVertex, TEdge> graph, EulerianTraversalResult<TVertex, TEdge> result)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        Assert.Equal(graph.EdgeCount, result.EdgePath.Count);
        Assert.Equal(graph.VertexCount == 0 ? 0 : result.EdgePath.Count + 1, result.VertexPath.Count);
        for (var i = 0; i < result.EdgePath.Count; i++)
        {
            Assert.True(graph.VertexComparer.Equals(result.VertexPath[i], result.EdgePath[i].Source));
            Assert.True(graph.VertexComparer.Equals(result.VertexPath[i + 1], result.EdgePath[i].Target));
        }

        Assert.Equal(
            graph.Edges.GroupBy(edge => (edge.Source, edge.Target)).Select(group => (group.Key, group.Count())).OrderBy(x => x.ToString()),
            result.EdgePath.GroupBy(edge => (edge.Source, edge.Target)).Select(group => (group.Key, group.Count())).OrderBy(x => x.ToString()));
        if (result.HasEulerianCircuit && result.VertexPath.Count > 0)
        {
            Assert.True(graph.VertexComparer.Equals(result.VertexPath[0], result.VertexPath[^1]));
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
