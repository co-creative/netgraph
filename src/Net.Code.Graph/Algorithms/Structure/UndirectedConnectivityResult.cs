namespace Net.Code.Graph.Algorithms.Structure;

/// <summary>
/// Result of undirected connectivity analysis.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedConnectivityResult<TVertex, TEdge>
{
    internal UndirectedConnectivityResult(
        IReadOnlyList<TVertex> articulationPoints,
        IReadOnlyList<TEdge> bridges)
    {
        ArgumentNullException.ThrowIfNull(articulationPoints);
        ArgumentNullException.ThrowIfNull(bridges);

        ArticulationPoints = ReadOnlyResults.List(articulationPoints);
        Bridges = ReadOnlyResults.List(bridges);
    }

    /// <summary>
    /// Gets articulation points (cut vertices).
    /// </summary>
    public IReadOnlyList<TVertex> ArticulationPoints { get; }

    /// <summary>
    /// Gets bridge edges (cut edges).
    /// </summary>
    public IReadOnlyList<TEdge> Bridges { get; }
}
