using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Structures;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Random sequences of additions and removals must leave a graph identical, in content and order, to a simple
/// list model, and algorithms on it must agree with the same algorithms on a graph freshly built from the model.
/// </summary>
public sealed class RemovalPropertyTests
{
    public static TheoryData<int> SeedData() => DifferentialTests.SeedData();

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Directed_graphs_match_the_model(int seed)
    {
        Run(seed, VertexKinds.Int, directed: true);
        Run(seed, VertexKinds.String, directed: true);
        Run(seed, VertexKinds.Struct, directed: true);
        Run(seed, VertexKinds.Class, directed: true);
    }

    [Theory]
    [MemberData(nameof(SeedData))]
    public void Undirected_graphs_match_the_model(int seed)
    {
        Run(seed, VertexKinds.Int, directed: false);
        Run(seed, VertexKinds.String, directed: false);
        Run(seed, VertexKinds.Struct, directed: false);
        Run(seed, VertexKinds.Class, directed: false);
    }

    private static void Run<TVertex>(int seed, VertexKind<TVertex> kind, bool directed)
        where TVertex : notnull
    {
        var random = new Random(seed);
        var comparer = kind.Comparer;
        var edgeComparer = new EdgeComparer<TVertex>(comparer);
        var directedGraph = directed ? Graph.CreateDirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer) : null;
        var undirectedGraph = directed ? null : Graph.CreateUndirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
        var vertices = new List<TVertex>();
        var edges = new List<WEdge<TVertex>>();
        var span = 4 + random.Next(20);

        for (var step = 0; step < 150; step++)
        {
            var op = random.Next(10);
            if (op < 4)
            {
                var edge = new WEdge<TVertex>(kind.Map(random.Next(span), random), kind.Map(random.Next(span), random), random.Next(5));
                Add(edge.Source);
                Add(edge.Target);
                edges.Add(edge);
                if (directed) directedGraph!.AddEdge(edge); else undirectedGraph!.AddEdge(edge);
            }
            else if (op < 5)
            {
                var vertex = kind.Map(random.Next(span), random);
                var expected = Add(vertex);
                Assert.Equal(expected, directed ? directedGraph!.AddVertex(vertex) : undirectedGraph!.AddVertex(vertex));
            }
            else if (op < 7 && edges.Count > 0)
            {
                // Remove an existing edge, or a fresh look-alike that may match nothing.
                var edge = random.Next(4) == 0
                    ? new WEdge<TVertex>(kind.Map(random.Next(span), random), kind.Map(random.Next(span), random), random.Next(5))
                    : edges[random.Next(edges.Count)];
                var index = edges.FindIndex(e => EqualityComparer<WEdge<TVertex>>.Default.Equals(e, edge)); // the edge type's own equality
                var removed = directed ? directedGraph!.RemoveEdge(edge) : undirectedGraph!.RemoveEdge(edge);
                Assert.Equal(index >= 0, removed);
                if (index >= 0) edges.RemoveAt(index);
            }
            else if (op < 8)
            {
                var vertex = kind.Map(random.Next(span), random);
                var present = vertices.FindIndex(v => comparer.Equals(v, vertex));
                Assert.Equal(present >= 0, directed ? directedGraph!.RemoveVertex(vertex) : undirectedGraph!.RemoveVertex(vertex));
                if (present >= 0)
                {
                    var stored = vertices[present];
                    vertices.RemoveAt(present);
                    edges.RemoveAll(e => comparer.Equals(e.Source, stored) || comparer.Equals(e.Target, stored));
                }
            }
            else if (op < 9)
            {
                var weight = random.Next(5);
                var expected = edges.RemoveAll(e => e.Weight == weight);
                Assert.Equal(expected, directed ? directedGraph!.RemoveEdgeWhere(e => e.Weight == weight) : undirectedGraph!.RemoveEdgeWhere(e => e.Weight == weight));
            }
            else
            {
                Check();
            }
        }

        Check();

        bool Add(TVertex vertex)
        {
            if (vertices.Exists(v => comparer.Equals(v, vertex)))
            {
                return false;
            }

            vertices.Add(vertex);
            return true;
        }

        void Check()
        {
            if (directed)
            {
                var fresh = Graph.CreateDirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
                fresh.AddVertices(vertices);
                fresh.AddEdges(edges);
                CompareContent(directedGraph!.Vertices, directedGraph.Edges, directedGraph.VertexCount, directedGraph.EdgeCount);
                foreach (var vertex in vertices)
                {
                    Assert.Equal(fresh.OutEdges(vertex), directedGraph.OutEdges(vertex), edgeComparer);
                }

                if (vertices.Count > 0)
                {
                    Assert.Equal(Distances(fresh.ShortestPaths(vertices[0], e => e.Weight)), Distances(directedGraph.ShortestPaths(vertices[0], e => e.Weight)));
                }
            }
            else
            {
                var fresh = Graph.CreateUndirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
                fresh.AddVertices(vertices);
                fresh.AddEdges(edges);
                CompareContent(undirectedGraph!.Vertices, undirectedGraph.Edges, undirectedGraph.VertexCount, undirectedGraph.EdgeCount);
                foreach (var vertex in vertices)
                {
                    Assert.Equal(fresh.AdjacentEdges(vertex), undirectedGraph.AdjacentEdges(vertex), edgeComparer);
                }

                if (vertices.Count > 0)
                {
                    Assert.Equal(Distances(fresh.ShortestPaths(vertices[0], e => e.Weight)), Distances(undirectedGraph.ShortestPaths(vertices[0], e => e.Weight)));
                }
            }
        }

        void CompareContent(IReadOnlyList<TVertex> actualVertices, IReadOnlyList<WEdge<TVertex>> actualEdges, int vertexCount, int edgeCount)
        {
            Assert.Equal(vertices.Count, vertexCount);
            Assert.Equal(edges.Count, edgeCount);
            Assert.Equal(vertices, actualVertices, comparer);
            Assert.Equal(edges, actualEdges, edgeComparer);
        }

        int?[] Distances(global::Net.Code.Graph.Algorithms.ShortestPaths.ShortestPathResult<TVertex, WEdge<TVertex>, int> result) =>
            [.. vertices.Select(result.DistanceTo)];
    }

    private sealed class EdgeComparer<TVertex>(IEqualityComparer<TVertex> comparer) : IEqualityComparer<WEdge<TVertex>>
    {
        public bool Equals(WEdge<TVertex> x, WEdge<TVertex> y) =>
            comparer.Equals(x.Source, y.Source) && comparer.Equals(x.Target, y.Target) && x.Weight == y.Weight;

        public int GetHashCode(WEdge<TVertex> obj) => HashCode.Combine(comparer.GetHashCode(obj.Source!), comparer.GetHashCode(obj.Target!), obj.Weight);
    }
}
