using Net.Code.Graph.Algorithms.Resilience;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Connectivity resilience metrics for undirected graphs.
/// </summary>
public static class ResilienceExtensions
{
    /// <summary>
    /// Computes edge and vertex connectivity baselines for an undirected graph.
    /// </summary>
    /// <remarks>
    /// A graph with at most one vertex counts as connected, and a disconnected graph has both measures 0. Both measures
    /// are capped at the minimum degree, where a self-loop counts two. Edge connectivity takes one maximum flow per
    /// vertex, and vertex connectivity one per non-adjacent pair among the first κ + 1 vertices (Even's algorithm); each
    /// flow stops at the best value found so far.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="cancellationToken">A token that cancels the computation between maximum flows.</param>
    /// <returns>Connectivity resilience result.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static ConnectivityResilienceResult<TVertex> ConnectivityResilience<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var (isConnected, edgeConnectivity, vertexConnectivity) = ResilienceCore.Analyze(Topology<TVertex, TEdge>.Of(graph), cancellationToken);
        return new ConnectivityResilienceResult<TVertex>(isConnected, edgeConnectivity, vertexConnectivity);
    }

    /// <summary>
    /// Computes global edge connectivity: the fewest edges whose removal disconnects the graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="cancellationToken">A token that cancels the computation between maximum flows.</param>
    /// <returns>Edge connectivity value.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static int EdgeConnectivity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.ConnectivityResilience(cancellationToken).EdgeConnectivity;

    /// <summary>
    /// Computes global vertex connectivity: the fewest vertices whose removal disconnects the graph, capped at the
    /// minimum degree.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="cancellationToken">A token that cancels the computation between maximum flows.</param>
    /// <returns>Vertex connectivity value.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static int VertexConnectivity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        graph.ConnectivityResilience(cancellationToken).VertexConnectivity;
}
