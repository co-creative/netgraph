namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Random sequences of additions and removals must leave a graph identical, in content and order, to a simple
/// list model, and algorithms on it must agree with the same algorithms on a graph freshly built from the model.
/// </summary>
public sealed class RemovalPropertyTests
{
    public static List<int> SeedData() => DifferentialTests.SeedData();

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Directed_graphs_match_the_model(int seed)
    {
        await Run(seed, VertexKinds.Int, directed: true);
        await Run(seed, VertexKinds.String, directed: true);
        await Run(seed, VertexKinds.Struct, directed: true);
        await Run(seed, VertexKinds.Class, directed: true);
    }

    [Test]
    [MethodDataSource(nameof(SeedData))]
    public async Task Undirected_graphs_match_the_model(int seed)
    {
        await Run(seed, VertexKinds.Int, directed: false);
        await Run(seed, VertexKinds.String, directed: false);
        await Run(seed, VertexKinds.Struct, directed: false);
        await Run(seed, VertexKinds.Class, directed: false);
    }

    private static async Task Run<TVertex>(int seed, VertexKind<TVertex> kind, bool directed)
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
                await Assert.That(directed ? directedGraph!.AddVertex(vertex) : undirectedGraph!.AddVertex(vertex)).IsEqualTo(expected);
            }
            else if (op < 7 && edges.Count > 0)
            {
                // Remove an existing edge, or a fresh look-alike that may match nothing.
                var edge = random.Next(4) == 0
                    ? new WEdge<TVertex>(kind.Map(random.Next(span), random), kind.Map(random.Next(span), random), random.Next(5))
                    : edges[random.Next(edges.Count)];
                var index = edges.FindIndex(e => EqualityComparer<WEdge<TVertex>>.Default.Equals(e, edge)); // the edge type's own equality
                var removed = directed ? directedGraph!.RemoveEdge(edge) : undirectedGraph!.RemoveEdge(edge);
                await Assert.That(removed).IsEqualTo(index >= 0);
                if (index >= 0) edges.RemoveAt(index);
            }
            else if (op < 8)
            {
                var vertex = kind.Map(random.Next(span), random);
                var present = vertices.FindIndex(v => comparer.Equals(v, vertex));
                await Assert.That(directed ? directedGraph!.RemoveVertex(vertex) : undirectedGraph!.RemoveVertex(vertex)).IsEqualTo(present >= 0);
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
                await Assert.That(directed ? directedGraph!.RemoveEdgeWhere(e => e.Weight == weight) : undirectedGraph!.RemoveEdgeWhere(e => e.Weight == weight)).IsEqualTo(expected);
            }
            else
            {
                await Check();
            }
        }

        await Check();

        bool Add(TVertex vertex)
        {
            if (vertices.Exists(v => comparer.Equals(v, vertex)))
            {
                return false;
            }

            vertices.Add(vertex);
            return true;
        }

        async Task Check()
        {
            if (directed)
            {
                var fresh = Graph.CreateDirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
                fresh.AddVertices(vertices);
                fresh.AddEdges(edges);
                await CompareContent(directedGraph!.Vertices, directedGraph.Edges, directedGraph.VertexCount, directedGraph.EdgeCount);
                foreach (var vertex in vertices)
                {
                    await Assert.That(directedGraph.OutEdges(vertex)).IsEquivalentTo(fresh.OutEdges(vertex), edgeComparer, CollectionOrdering.Matching);
                }

                if (vertices.Count > 0)
                {
                    await Assert.That(Distances(directedGraph.ShortestPaths(vertices[0], e => e.Weight))).IsEquivalentTo(Distances(fresh.ShortestPaths(vertices[0], e => e.Weight)), CollectionOrdering.Matching);
                }
            }
            else
            {
                var fresh = Graph.CreateUndirected<TVertex, WEdge<TVertex>>(kind.ExplicitComparer);
                fresh.AddVertices(vertices);
                fresh.AddEdges(edges);
                await CompareContent(undirectedGraph!.Vertices, undirectedGraph.Edges, undirectedGraph.VertexCount, undirectedGraph.EdgeCount);
                foreach (var vertex in vertices)
                {
                    await Assert.That(undirectedGraph.AdjacentEdges(vertex)).IsEquivalentTo(fresh.AdjacentEdges(vertex), edgeComparer, CollectionOrdering.Matching);
                }

                if (vertices.Count > 0)
                {
                    await Assert.That(Distances(undirectedGraph.ShortestPaths(vertices[0], e => e.Weight))).IsEquivalentTo(Distances(fresh.ShortestPaths(vertices[0], e => e.Weight)), CollectionOrdering.Matching);
                }
            }
        }

        async Task CompareContent(IReadOnlyList<TVertex> actualVertices, IReadOnlyList<WEdge<TVertex>> actualEdges, int vertexCount, int edgeCount)
        {
            await Assert.That(vertexCount).IsEqualTo(vertices.Count);
            await Assert.That(edgeCount).IsEqualTo(edges.Count);
            await Assert.That(actualVertices).IsEquivalentTo(vertices, comparer, CollectionOrdering.Matching);
            await Assert.That(actualEdges).IsEquivalentTo(edges, edgeComparer, CollectionOrdering.Matching);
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
