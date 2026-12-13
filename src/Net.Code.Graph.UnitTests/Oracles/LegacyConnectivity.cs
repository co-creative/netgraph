using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>Frozen copy of the recursive articulation point and bridge analysis (test oracle).</summary>
internal static class LegacyConnectivity
{
    public static (List<TVertex> ArticulationPoints, TEdge[] Bridges) AnalyzeConnectivity<TVertex, TEdge>(
    IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var comparer = graph.VertexComparer;
        var orderedVertices = GetOrderedVertices(graph, comparer);
        var adjacency = CreateVertexAdjacency(orderedVertices, comparer);
        var indexedEdges = graph.Edges.Select((edge, index) => new IndexedEdge<TEdge>(edge, index)).ToArray();

        foreach (var indexedEdge in indexedEdges)
        {
            var edge = indexedEdge.Edge;
            if (!adjacency.TryGetValue(edge.Source, out var sourceAdjacency))
            {
                sourceAdjacency = [];
                adjacency[edge.Source] = sourceAdjacency;
                orderedVertices.Add(edge.Source);
            }

            sourceAdjacency.Add(new AdjacentVertex<TVertex>(indexedEdge.Index, edge.Target));

            if (comparer.Equals(edge.Source, edge.Target))
            {
                continue;
            }

            if (!adjacency.TryGetValue(edge.Target, out var targetAdjacency))
            {
                targetAdjacency = [];
                adjacency[edge.Target] = targetAdjacency;
                orderedVertices.Add(edge.Target);
            }

            targetAdjacency.Add(new AdjacentVertex<TVertex>(indexedEdge.Index, edge.Source));
        }

        var visited = new HashSet<TVertex>(comparer);
        var discoveredAt = new Dictionary<TVertex, int>(comparer);
        var lowLink = new Dictionary<TVertex, int>(comparer);
        var articulationSet = new HashSet<TVertex>(comparer);
        var articulationPoints = new List<TVertex>();
        var bridgeByIndex = new bool[indexedEdges.Length];
        var time = 0;

        foreach (var root in orderedVertices)
        {
            if (visited.Contains(root))
            {
                continue;
            }

            DepthFirst(root, -1);
        }

        articulationPoints = orderedVertices
            .Where(articulationSet.Contains)
            .ToList();

        var bridges = indexedEdges
            .Where(indexedEdge => bridgeByIndex[indexedEdge.Index])
            .Select(indexedEdge => indexedEdge.Edge)
            .ToArray();

        return (articulationPoints, bridges);

        void DepthFirst(TVertex vertex, int parentEdgeIndex)
        {
            visited.Add(vertex);
            time++;
            discoveredAt[vertex] = time;
            lowLink[vertex] = time;

            var childCount = 0;
            foreach (var adjacent in adjacency[vertex])
            {
                if (adjacent.EdgeIndex == parentEdgeIndex)
                {
                    continue;
                }

                var neighbor = adjacent.Vertex;
                if (!visited.Contains(neighbor))
                {
                    childCount++;
                    DepthFirst(neighbor, adjacent.EdgeIndex);
                    lowLink[vertex] = Math.Min(lowLink[vertex], lowLink[neighbor]);

                    if (parentEdgeIndex >= 0 && lowLink[neighbor] >= discoveredAt[vertex])
                    {
                        AddArticulationPoint(vertex);
                    }

                    if (lowLink[neighbor] > discoveredAt[vertex])
                    {
                        bridgeByIndex[adjacent.EdgeIndex] = true;
                    }
                }
                else
                {
                    lowLink[vertex] = Math.Min(lowLink[vertex], discoveredAt[neighbor]);
                }
            }

            if (parentEdgeIndex < 0 && childCount > 1)
            {
                AddArticulationPoint(vertex);
            }
        }

        void AddArticulationPoint(TVertex vertex)
        {
            articulationSet.Add(vertex);
        }
    }

    private static List<TVertex> GetOrderedVertices<TVertex, TEdge>(
    IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
    IEqualityComparer<TVertex> comparer)
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
    {
        var vertices = new List<TVertex>();
        var seen = new HashSet<TVertex>(comparer);

        foreach (var vertex in graph.Vertices)
        {
            if (seen.Add(vertex))
            {
                vertices.Add(vertex);
            }
        }

        foreach (var edge in graph.Edges)
        {
            if (seen.Add(edge.Source))
            {
                vertices.Add(edge.Source);
            }

            if (seen.Add(edge.Target))
            {
                vertices.Add(edge.Target);
            }
        }

        return vertices;
    }

    private static Dictionary<TVertex, List<AdjacentVertex<TVertex>>> CreateVertexAdjacency<TVertex>(
    IEnumerable<TVertex> vertices,
    IEqualityComparer<TVertex> comparer)
    where TVertex : notnull
    {
        var adjacency = new Dictionary<TVertex, List<AdjacentVertex<TVertex>>>(comparer);
        foreach (var vertex in vertices)
        {
            adjacency[vertex] = [];
        }

        return adjacency;
    }

    private readonly record struct IndexedEdge<TEdge>(TEdge Edge, int Index);

    private readonly record struct AdjacentVertex<TVertex>(int EdgeIndex, TVertex Vertex);
}
