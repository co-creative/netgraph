using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Structure analysis algorithms for directed graphs. All run in O(V + E) without recursion.
/// </summary>
public static class StructureAnalysisExtensions
{
    /// <summary>
    /// Orders the vertices so that every edge points forward (Kahn's algorithm).
    /// </summary>
    /// <remarks>
    /// Among vertices that are ready at the same time, the one added to the graph first comes first, so the order is
    /// deterministic. When the graph has a cycle, the order covers only the vertices before it, and
    /// <see cref="TopologicalSortResult{TVertex}.CycleVertices"/> lists the vertices on or behind a cycle, and
    /// <see cref="TopologicalSortResult{TVertex}.Cycle"/> one directed cycle, in order.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The topological order and any cycle vertices.</returns>
    public static TopologicalSortResult<TVertex> TopologicalSort<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (order, count, inDegree) = StructureCore.TopologicalOrder(topology);
        var vertices = StructureCore.ToVertices(topology, order, count);
        if (count == topology.VertexCount)
        {
            return new TopologicalSortResult<TVertex>(vertices, [], []);
        }

        var cycle = new List<TVertex>(topology.VertexCount - count);
        for (var v = 0; v < topology.VertexCount; v++)
        {
            if (inDegree[v] > 0)
            {
                cycle.Add(topology.Vertices[v]);
            }
        }

        var directedCycle = StructureCore.LeftoverCycle(topology, inDegree);
        return new TopologicalSortResult<TVertex>(vertices, cycle, StructureCore.ToVertices(topology, directedCycle, directedCycle.Length));
    }

    /// <summary>
    /// Finds the weakly connected components: groups of vertices connected when edge directions are ignored.
    /// </summary>
    /// <remarks>Components are ordered by their first vertex in insertion order; vertices inside a component are in breadth-first order.</remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The components.</returns>
    public static ConnectedComponentsResult<TVertex> WeaklyConnectedComponents<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (componentOf, components) = StructureCore.ConnectedComponents(topology);
        return ToResult(topology, componentOf, components);
    }

    /// <summary>
    /// Finds the strongly connected components: maximal groups of vertices that can all reach each other
    /// (Kosaraju's algorithm).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The components, in topological order of the condensed graph (sources first).</returns>
    public static ConnectedComponentsResult<TVertex> StronglyConnectedComponents<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (componentOf, components) = StructureCore.StronglyConnectedComponents(topology);
        return ToResult(topology, componentOf, components);
    }

    internal static ConnectedComponentsResult<TVertex> ToResult<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, int[] componentOf, List<int[]> components)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var lists = new IReadOnlyList<TVertex>[components.Count];
        for (var i = 0; i < lists.Length; i++)
        {
            lists[i] = StructureCore.ToVertices(topology, components[i], components[i].Length);
        }

        return new ConnectedComponentsResult<TVertex>(
            lists,
            vertex => topology.TryGetId(vertex, out var id) ? componentOf[id] : -1);
    }
}
