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
    /// <returns>Connectivity resilience result.</returns>
    public ConnectivityResilienceResult<TVertex> Connectivity() =>
        _graph.ConnectivityResilience();

    /// <summary>
    /// Computes global edge connectivity.
    /// </summary>
    /// <returns>Edge connectivity value.</returns>
    public int EdgeConnectivity() =>
        _graph.EdgeConnectivity();

    /// <summary>
    /// Computes global vertex connectivity.
    /// </summary>
    /// <returns>Vertex connectivity value.</returns>
    public int VertexConnectivity() =>
        _graph.VertexConnectivity();
}
