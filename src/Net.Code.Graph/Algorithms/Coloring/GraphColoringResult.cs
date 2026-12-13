namespace Net.Code.Graph.Algorithms.Coloring;

/// <summary>
/// Result of a graph coloring algorithm.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class GraphColoringResult<TVertex>
    where TVertex : notnull
{
    internal GraphColoringResult(
        IReadOnlyDictionary<TVertex, int> colors,
        int colorCount)
    {
        ArgumentNullException.ThrowIfNull(colors);

        Colors = ReadOnlyResults.Dictionary(colors);
        ColorCount = colorCount;
    }

    /// <summary>
    /// Gets color assignments by vertex.
    /// </summary>
    public IReadOnlyDictionary<TVertex, int> Colors { get; }

    /// <summary>
    /// Gets the number of colors used.
    /// </summary>
    public int ColorCount { get; }

    /// <summary>
    /// Gets the color assigned to a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Color index, or <c>-1</c> when the vertex is not present.</returns>
    public int GetColor(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return Colors.TryGetValue(vertex, out var color) ? color : -1;
    }
}
