using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Traversal;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Breadth-first and depth-first traversal for directed and undirected graphs.
/// </summary>
/// <remarks>
/// Both run in O(V + E) on the graph's cached adjacency snapshot and follow edges in insertion order, so the
/// visit order is deterministic. Neither recurses, so arbitrarily deep graphs are safe.
/// </remarks>
public static class TraversalExtensions
{
    /// <summary>
    /// Visits every vertex reachable from <paramref name="start"/> along out-edges, nearest first.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to traverse.</param>
    /// <param name="start">The start vertex; must be in the graph.</param>
    /// <returns>The reached vertices in breadth-first order, starting with <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    public static BreadthFirstTraversalResult<TVertex> BreadthFirst<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex start)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        return new(StructureCore.BreadthFirstOrder(topology, topology.GetRequiredId(start, nameof(start), "start vertex")));
    }

    /// <summary>
    /// Visits every vertex reachable from <paramref name="start"/>, nearest first.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to traverse.</param>
    /// <param name="start">The start vertex; must be in the graph.</param>
    /// <returns>The reached vertices in breadth-first order, starting with <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    public static BreadthFirstTraversalResult<TVertex> BreadthFirst<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex start)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        return new(StructureCore.BreadthFirstOrder(topology, topology.GetRequiredId(start, nameof(start), "start vertex")));
    }

    /// <summary>
    /// Visits every vertex reachable from <paramref name="start"/> along out-edges, going as deep as possible first.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to traverse.</param>
    /// <param name="start">The start vertex; must be in the graph.</param>
    /// <returns>The reached vertices in depth-first pre-order, starting with <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    public static DepthFirstTraversalResult<TVertex> DepthFirst<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex start)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        return new(StructureCore.DepthFirstOrder(topology, topology.GetRequiredId(start, nameof(start), "start vertex")));
    }

    /// <summary>
    /// Visits every vertex reachable from <paramref name="start"/>, going as deep as possible first.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to traverse.</param>
    /// <param name="start">The start vertex; must be in the graph.</param>
    /// <returns>The reached vertices in depth-first pre-order, starting with <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
    public static DepthFirstTraversalResult<TVertex> DepthFirst<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex start)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var topology = Topology<TVertex, TEdge>.Of(graph);
        return new(StructureCore.DepthFirstOrder(topology, topology.GetRequiredId(start, nameof(start), "start vertex")));
    }
}
