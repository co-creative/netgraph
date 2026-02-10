namespace Net.Code.Graph.Algorithms.Traversal;

/// <summary>
/// Options for traversal algorithms.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class TraversalOptions<TVertex>
{
    /// <summary>
    /// Gets or sets the comparer used by traversal internals for visited-vertex tracking.
    /// </summary>
    public IEqualityComparer<TVertex>? VertexComparer { get; init; }
}
