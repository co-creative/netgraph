using Net.Code.Graph.Algorithms;
using Net.Code.Graph.Algorithms.Condensation;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Condensation of directed graphs: the graph of their strongly or weakly connected components.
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
        where TEdge : IEdge<TVertex> =>
        graph.Condensation(ComponentKind.Strong);

    /// <summary>
    /// Condenses every strongly or weakly connected component into one vertex.
    /// </summary>
    /// <remarks>
    /// Strong components give the same result as
    /// <see cref="Condensation{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge})"/>. No edge joins two weak
    /// components, so their condensed graph has no edges; the components come in the order of
    /// <see cref="StructureAnalysisExtensions.WeaklyConnectedComponents{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge})"/>.
    /// Runs in O(V + E).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="kind">Which components to condense.</param>
    /// <returns>The components, the component of every vertex and the condensed graph.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not a defined value.</exception>
    public static CondensationResult<TVertex, TEdge> Condensation<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, ComponentKind kind)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (componentOf, components) = kind switch
        {
            ComponentKind.Strong => StructureCore.StronglyConnectedComponents(topology),
            ComponentKind.Weak => StructureCore.ConnectedComponents(topology),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown kind of component."),
        };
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
