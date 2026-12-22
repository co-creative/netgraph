using Net.Code.Graph.Algorithms.Eulerian;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Covering a graph with trails, for graphs that have no single Eulerian trail.
/// </summary>
public static class EulerianTrailCoverExtensions
{
    /// <summary>
    /// Covers a directed graph with the fewest trails that together use every edge exactly once, each along the edge directions.
    /// </summary>
    /// <remarks>
    /// A weakly connected component needs one trail for every outgoing edge that a vertex has more than incoming ones, and
    /// at least one if it has edges.
    /// Runs in O(V + E).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The trails.</returns>
    public static EulerianTrailCoverResult<TVertex, TEdge> EulerianTrailCover<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Cover(Topology<TVertex, TEdge>.Of(graph));
    }

    /// <summary>
    /// Covers an undirected graph with the fewest trails that together use every edge exactly once.
    /// </summary>
    /// <remarks>
    /// A connected component needs one trail for every two vertices of odd degree, and at least one if it has edges.
    /// Runs in O(V + E).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The trails.</returns>
    public static EulerianTrailCoverResult<TVertex, TEdge> EulerianTrailCover<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Cover(Topology<TVertex, TEdge>.Of(graph));
    }

    private static EulerianTrailCoverResult<TVertex, TEdge> Cover<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var trails = TrailCoverCore.Cover(topology);
        var result = new EulerianTrail<TVertex, TEdge>[trails.Count];
        for (var i = 0; i < result.Length; i++)
        {
            var (vertexIds, edgeIds) = trails[i];
            result[i] = new EulerianTrail<TVertex, TEdge>(
                Array.ConvertAll(vertexIds, v => topology.Vertices[v]),
                Array.ConvertAll(edgeIds, e => topology.Edges[e]),
                vertexIds[0] == vertexIds[^1]);
        }

        return new EulerianTrailCoverResult<TVertex, TEdge>(result);
    }
}
