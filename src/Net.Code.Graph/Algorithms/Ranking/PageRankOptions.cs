namespace Net.Code.Graph.Algorithms.Ranking;

/// <summary>
/// Options for PageRank computation.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class PageRankOptions<TVertex>
    where TVertex : notnull
{
    /// <summary>
    /// Gets or sets damping factor in [0, 1].
    /// </summary>
    public double DampingFactor { get; init; } = 0.85d;

    /// <summary>
    /// Gets or sets maximum number of iterations.
    /// </summary>
    public int MaxIterations { get; init; } = 1000;

    /// <summary>
    /// Gets or sets convergence tolerance for L1 delta.
    /// </summary>
    public double Tolerance { get; init; } = 1e-8d;

    /// <summary>
    /// Gets or sets optional vertex comparer.
    /// </summary>
    public IEqualityComparer<TVertex>? VertexComparer { get; init; }
}
