namespace Net.Code.Graph.Algorithms.Ranking;

/// <summary>
/// Result of centrality metrics computation.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class CentralityMetricsResult<TVertex>
    where TVertex : notnull
{
    internal CentralityMetricsResult(
        IReadOnlyDictionary<TVertex, double> closeness,
        IReadOnlyDictionary<TVertex, double> betweenness)
    {
        ArgumentNullException.ThrowIfNull(closeness);
        ArgumentNullException.ThrowIfNull(betweenness);

        Closeness = ReadOnlyResults.Dictionary(closeness);
        Betweenness = ReadOnlyResults.Dictionary(betweenness);
    }

    /// <summary>
    /// Gets closeness centrality values.
    /// </summary>
    public IReadOnlyDictionary<TVertex, double> Closeness { get; }

    /// <summary>
    /// Gets betweenness centrality values.
    /// </summary>
    public IReadOnlyDictionary<TVertex, double> Betweenness { get; }

    /// <summary>
    /// Gets closeness score for a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Score, or 0 when vertex is not present.</returns>
    public double GetCloseness(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return Closeness.TryGetValue(vertex, out var score) ? score : 0d;
    }

    /// <summary>
    /// Gets betweenness score for a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Score, or 0 when vertex is not present.</returns>
    public double GetBetweenness(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return Betweenness.TryGetValue(vertex, out var score) ? score : 0d;
    }
}
