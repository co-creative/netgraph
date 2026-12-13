namespace Net.Code.Graph.Algorithms.Ranking;

/// <summary>
/// Result of PageRank computation.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class PageRankResult<TVertex>
    where TVertex : notnull
{
    internal PageRankResult(
        IReadOnlyDictionary<TVertex, double> scores,
        int iterationCount,
        bool converged)
    {
        ArgumentNullException.ThrowIfNull(scores);

        Scores = ReadOnlyResults.Dictionary(scores);
        IterationCount = iterationCount;
        Converged = converged;
    }

    /// <summary>
    /// Gets scores by vertex.
    /// </summary>
    public IReadOnlyDictionary<TVertex, double> Scores { get; }

    /// <summary>
    /// Gets iterations performed.
    /// </summary>
    public int IterationCount { get; }

    /// <summary>
    /// Gets a value indicating whether convergence criteria was reached.
    /// </summary>
    public bool Converged { get; }

    /// <summary>
    /// Gets rank score for a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Score, or 0 when vertex is not present.</returns>
    public double GetScore(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return Scores.TryGetValue(vertex, out var score) ? score : 0d;
    }
}
