using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Coloring;

namespace Net.Code.Graph;

/// <summary>
/// Coloring algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedColoringAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedColoringAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes a deterministic greedy coloring.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Coloring result.</returns>
    public GraphColoringResult<TVertex> Greedy(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.GreedyColoring(vertexComparer);
}
