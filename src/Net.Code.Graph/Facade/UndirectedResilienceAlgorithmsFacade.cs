using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Resilience;

namespace Net.Code.Graph;

/// <summary>
/// Connectivity resilience algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedResilienceAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedResilienceAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes edge and vertex connectivity baselines.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Connectivity resilience result.</returns>
    public ConnectivityResilienceResult<TVertex> Connectivity(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.ConnectivityResilience(vertexComparer);

    /// <summary>
    /// Computes global edge connectivity.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Edge connectivity value.</returns>
    public int EdgeConnectivity(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.EdgeConnectivity(vertexComparer);

    /// <summary>
    /// Computes global vertex connectivity.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Vertex connectivity value.</returns>
    public int VertexConnectivity(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.VertexConnectivity(vertexComparer);
}
