using Net.Code.Graph.Algorithms;
using Net.Code.Graph.Algorithms.Condensation;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Condensation of directed graphs: the graph of their strongly connected components.
/// </summary>
public static class CondensationExtensions
{
    /// <summary>
    /// Condenses every strongly connected component into one vertex, which gives a directed acyclic graph of the
    /// components.
    /// </summary>
    /// <remarks>
    /// The components and their order are those of
    /// <see cref="StructureAnalysisExtensions.StronglyConnectedComponents{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge})"/>,
    /// so a component has the same index in both results. Runs in O(V + E).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The components, the component of every vertex and the condensed graph.</returns>
    public static CondensationResult<TVertex, TEdge> Condensation<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (componentOf, components) = StructureCore.StronglyConnectedComponents(topology);
        var condensed = CondensationCore.CondensedEdges(topology, componentOf);

        var lists = new IReadOnlyList<TVertex>[components.Count];
        for (var i = 0; i < lists.Length; i++)
        {
            lists[i] = ReadOnlyResults.List(StructureCore.ToVertices(topology, components[i], components[i].Length));
        }

        var condensedGraph = new DirectedAdjacencyGraph<int, CondensedEdge<TEdge>>(components.Count, condensed.Count);
        for (var i = 0; i < components.Count; i++)
        {
            condensedGraph.AddVertex(i);
        }

        foreach (var (source, target, edgeIds) in condensed)
        {
            var edges = new TEdge[edgeIds.Count];
            for (var i = 0; i < edges.Length; i++)
            {
                edges[i] = topology.Edges[edgeIds[i]];
            }

            condensedGraph.AddEdge(new CondensedEdge<TEdge>(source, target, edges));
        }

        return new CondensationResult<TVertex, TEdge>(
            lists,
            vertex => topology.TryGetId(vertex, out var id) ? componentOf[id] : -1,
            condensedGraph);
    }
}
