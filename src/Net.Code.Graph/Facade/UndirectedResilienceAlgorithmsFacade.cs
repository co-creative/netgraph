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
    /// <param name="cancellationToken">A token that cancels the computation between maximum flows.</param>
    /// <returns>Connectivity resilience result.</returns>
    public ConnectivityResilienceResult<TVertex> Connectivity(CancellationToken cancellationToken = default) =>
        _graph.ConnectivityResilience(cancellationToken);

    /// <summary>
    /// Computes global edge connectivity.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the computation between maximum flows.</param>
    /// <returns>Edge connectivity value.</returns>
    public int EdgeConnectivity(CancellationToken cancellationToken = default) =>
        _graph.EdgeConnectivity(cancellationToken);

    /// <summary>
    /// Computes global vertex connectivity.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the computation between maximum flows.</param>
    /// <returns>Vertex connectivity value.</returns>
    public int VertexConnectivity(CancellationToken cancellationToken = default) =>
        _graph.VertexConnectivity(cancellationToken);
}
