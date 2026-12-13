using System.Numerics;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Minimum spanning forest algorithms for undirected graphs.
/// </summary>
/// <remarks>
/// Weights may be negative. Ties are broken by edge insertion order, so the result is deterministic, and Kruskal and
/// Prim choose the same edges whenever the minimum spanning forest is unique.
/// </remarks>
public static class MinimumSpanningTreeExtensions
{
    /// <summary>
    /// Computes a minimum spanning forest with Kruskal's algorithm in O(E log E).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The weight type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the weight of an edge; called once per edge.</param>
    /// <returns>The forest, with edges in ascending weight order.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A weight is not finite.</exception>
    /// <exception cref="OverflowException">The total weight overflows <typeparamref name="TCost"/>.</exception>
    public static MinimumSpanningForestResult<TVertex, TEdge, TCost> KruskalMinimumSpanningForest<TVertex, TEdge, TCost>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var weights = SpanningTreeCore.EvaluateWeights(topology.Edges, topology.EdgeCount, weight);
        return ToResult(topology, SpanningTreeCore.Kruskal(topology, weights));
    }

    /// <summary>
    /// Computes a minimum spanning forest with Prim's algorithm in O(E log E), growing one tree per component from
    /// its first vertex in insertion order.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <typeparam name="TCost">The weight type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the weight of an edge; called once per edge.</param>
    /// <returns>The forest, with edges in the order each tree grew.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A weight is not finite.</exception>
    /// <exception cref="OverflowException">The total weight overflows <typeparamref name="TCost"/>.</exception>
    public static MinimumSpanningForestResult<TVertex, TEdge, TCost> PrimMinimumSpanningForest<TVertex, TEdge, TCost>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var weights = SpanningTreeCore.EvaluateWeights(topology.Edges, topology.EdgeCount, weight);
        return ToResult(topology, SpanningTreeCore.Prim(topology, weights));
    }

    private static MinimumSpanningForestResult<TVertex, TEdge, TCost> ToResult<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology,
        SpanningTreeCore.Forest<TCost> forest)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var edges = new TEdge[forest.EdgeCount];
        for (var i = 0; i < edges.Length; i++)
        {
            edges[i] = topology.Edges[forest.EdgeIds[i]];
        }

        return new(edges, forest.TotalWeight, forest.ComponentCount, topology.VertexCount);
    }
}
