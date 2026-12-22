using Net.Code.Graph.Algorithms.Tours;

namespace Net.Code.Graph.Algorithms.Exact;

/// <summary>
/// The shortest tour an exact search found, and what it proved about the shortest tour possible.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class ExactTourResult<TVertex, TEdge>
{
    internal ExactTourResult(TourResult<TVertex, TEdge> tour, double lowerBound, bool isOptimal)
    {
        Tour = tour;
        LowerBound = lowerBound;
        IsOptimal = isOptimal;
    }

    /// <summary>
    /// Gets the shortest tour found.
    /// </summary>
    public TourResult<TVertex, TEdge> Tour { get; }

    /// <summary>
    /// Gets a length that no tour of the graph is shorter than. It equals the cost of <see cref="Tour"/> when that tour
    /// is proved to be the shortest.
    /// </summary>
    public double LowerBound { get; }

    /// <summary>
    /// Gets a value indicating whether the search proved that no tour is shorter, up to a relative rounding error of
    /// 10⁻⁹. When it is <see langword="false"/>, a limit stopped the search first.
    /// </summary>
    public bool IsOptimal { get; }
}
