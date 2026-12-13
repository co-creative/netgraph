using System.Numerics;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.SpanningTrees;

namespace Net.Code.Graph;

/// <summary>
/// Minimum spanning tree algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedSpanningTreeAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedSpanningTreeAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes a minimum spanning forest using Kruskal's algorithm.
    /// </summary>
    /// <typeparam name="TCost">The weight type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="weight">Gets the weight of an edge.</param>
    /// <returns>Minimum spanning forest result.</returns>
    public MinimumSpanningForestResult<TVertex, TEdge, TCost> Kruskal<TCost>(Func<TEdge, TCost> weight)
        where TCost : struct, INumber<TCost> =>
        _graph.KruskalMinimumSpanningForest(weight);

    /// <summary>
    /// Computes a minimum spanning forest using Prim's algorithm.
    /// </summary>
    /// <typeparam name="TCost">The weight type, inferred from <paramref name="weight"/>.</typeparam>
    /// <param name="weight">Gets the weight of an edge.</param>
    /// <returns>Minimum spanning forest result.</returns>
    public MinimumSpanningForestResult<TVertex, TEdge, TCost> Prim<TCost>(Func<TEdge, TCost> weight)
        where TCost : struct, INumber<TCost> =>
        _graph.PrimMinimumSpanningForest(weight);
}
