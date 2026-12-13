namespace Net.Code.Graph.Algorithms.Matching;

/// <summary>
/// Result of a matching algorithm.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class MatchingResult<TVertex, TEdge>
{
    internal MatchingResult(
        IReadOnlyList<TEdge> edges,
        IReadOnlyList<TVertex> matchedVertices)
    {
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(matchedVertices);

        Edges = ReadOnlyResults.List(edges);
        MatchedVertices = ReadOnlyResults.List(matchedVertices);
    }

    /// <summary>
    /// Gets matched edges.
    /// </summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>
    /// Gets matched vertices.
    /// </summary>
    public IReadOnlyList<TVertex> MatchedVertices { get; }

    /// <summary>
    /// Gets matched edge count.
    /// </summary>
    public int Size => Edges.Count;
}
