namespace Net.Code.Graph.Algorithms.Partitioning;

/// <summary>
/// A split of the vertices of a graph into two halves, and the total weight of the edges between them.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class BisectionResult<TVertex>
    where TVertex : notnull
{
    private readonly Func<TVertex, int> _sideOf;

    internal BisectionResult(TVertex[] first, TVertex[] second, double cutWeight, Func<TVertex, int> sideOf)
    {
        First = ReadOnlyResults.List(first);
        Second = ReadOnlyResults.List(second);
        CutWeight = cutWeight;
        _sideOf = sideOf;
    }

    /// <summary>
    /// Gets the vertices of the first half, in insertion order. When the number of vertices is odd, this half has
    /// the extra vertex.
    /// </summary>
    public IReadOnlyList<TVertex> First { get; }

    /// <summary>
    /// Gets the vertices of the second half, in insertion order.
    /// </summary>
    public IReadOnlyList<TVertex> Second { get; }

    /// <summary>
    /// Gets the total weight of the edges with one end in each half.
    /// </summary>
    public double CutWeight { get; }

    /// <summary>
    /// Determines whether a vertex is in the first half.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns><see langword="true"/> when the vertex is in <see cref="First"/>; <see langword="false"/> when it is in <see cref="Second"/>.</returns>
    /// <exception cref="KeyNotFoundException">The vertex is not in the graph.</exception>
    public bool IsInFirst(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _sideOf(vertex) switch
        {
            0 => true,
            1 => false,
            _ => throw new KeyNotFoundException($"The vertex '{vertex}' is not in the graph."),
        };
    }
}
