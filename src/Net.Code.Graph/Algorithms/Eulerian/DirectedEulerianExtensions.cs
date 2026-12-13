using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Eulerian trails and circuits of directed graphs: walks along the arrows that use every edge exactly once.
/// </summary>
public static class DirectedEulerianExtensions
{
    /// <summary>
    /// Finds whether a directed graph has an Eulerian trail or circuit, and builds one when it has.
    /// </summary>
    /// <remarks>
    /// A directed graph has an Eulerian circuit when every vertex has as many incoming as outgoing edges and the
    /// vertices with edges are connected, and an Eulerian trail when, in addition, one vertex may have one outgoing
    /// edge more than incoming (the start) and one vertex one incoming edge more than outgoing (the end). Isolated
    /// vertices are ignored, and a self-loop counts as one incoming and one outgoing edge. A circuit starts at the
    /// first vertex with an outgoing edge, in insertion order, and Hierholzer's algorithm takes edges in insertion
    /// order, so the result is the same on every run. A graph without edges has a circuit of length 0 at its first
    /// vertex. Runs in O(V + E) without recursion.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Whether a trail and a circuit exist, and the trail or circuit as vertices and edges.</returns>
    public static EulerianTraversalResult<TVertex, TEdge> EulerianTraversal<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (vertexIds, edgeIds, circuit) = DirectedEulerianCore.DirectedTrail(topology);
        if (vertexIds is null)
        {
            return new EulerianTraversalResult<TVertex, TEdge>(false, false, [], []);
        }

        var edges = new TEdge[edgeIds!.Length];
        for (var i = 0; i < edges.Length; i++)
        {
            edges[i] = topology.Edges[edgeIds[i]];
        }

        return new EulerianTraversalResult<TVertex, TEdge>(
            hasEulerianPath: true,
            hasEulerianCircuit: circuit,
            StructureCore.ToVertices(topology, vertexIds, vertexIds.Length),
            edges);
    }

    /// <summary>
    /// Determines whether a directed graph has an Eulerian trail: a walk along the arrows that uses every edge
    /// exactly once.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns><see langword="true"/> when an Eulerian trail exists.</returns>
    public static bool HasEulerianPath<TVertex, TEdge>(this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.EulerianTraversal().HasEulerianPath;

    /// <summary>
    /// Determines whether a directed graph has an Eulerian circuit: a walk along the arrows that uses every edge
    /// exactly once and ends where it started.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns><see langword="true"/> when an Eulerian circuit exists.</returns>
    public static bool HasEulerianCircuit<TVertex, TEdge>(this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.EulerianTraversal().HasEulerianCircuit;
}
