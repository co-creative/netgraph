namespace Net.Code.Graph.Algorithms.Resilience;

/// <summary>
/// Connectivity resilience metrics for an undirected graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class ConnectivityResilienceResult<TVertex>
    where TVertex : notnull
{
    internal ConnectivityResilienceResult(
        bool isConnected,
        int edgeConnectivity,
        int vertexConnectivity)
    {
        IsConnected = isConnected;
        EdgeConnectivity = edgeConnectivity;
        VertexConnectivity = vertexConnectivity;
    }

    /// <summary>
    /// Gets a value indicating whether the graph is connected.
    /// </summary>
    public bool IsConnected { get; }

    /// <summary>
    /// Gets global edge connectivity.
    /// </summary>
    public int EdgeConnectivity { get; }

    /// <summary>
    /// Gets global vertex connectivity.
    /// </summary>
    public int VertexConnectivity { get; }
}
