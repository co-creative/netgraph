using System.Numerics;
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

    /// <summary>
    /// Draws a random spanning tree of every connected component.
    /// </summary>
    /// <param name="weight">Gets the weight of an edge; every edge weighs 1 when left out.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different forest on every call.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The forest.</returns>
    public RandomSpanningForestResult<TVertex, TEdge> Random(Func<TEdge, double>? weight = null, int? seed = null, CancellationToken cancellationToken = default) =>
        _graph.RandomSpanningForest(weight, seed, cancellationToken);
}
