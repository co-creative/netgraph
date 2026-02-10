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
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Minimum spanning forest result.</returns>
    public MinimumSpanningForestResult<TVertex, TEdge> Kruskal(
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.KruskalMinimumSpanningForest(weightSelector, vertexComparer);

    /// <summary>
    /// Computes a minimum spanning forest using Prim's algorithm.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Minimum spanning forest result.</returns>
    public MinimumSpanningForestResult<TVertex, TEdge> Prim(
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.PrimMinimumSpanningForest(weightSelector, vertexComparer);
}
