namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Options for shortest path algorithms.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class ShortestPathOptions<TVertex>
{
    /// <summary>
    /// Gets or sets the comparer used for vertex equality.
    /// </summary>
    public IEqualityComparer<TVertex>? VertexComparer { get; init; }
}
