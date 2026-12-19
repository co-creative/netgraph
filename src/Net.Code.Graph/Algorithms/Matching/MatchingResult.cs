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
        IReadOnlyList<TVertex> matchedVertices,
        IReadOnlyList<TVertex>? vertexCover)
    {
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(matchedVertices);

        Edges = ReadOnlyResults.List(edges);
        MatchedVertices = ReadOnlyResults.List(matchedVertices);
        VertexCover = vertexCover is null ? null : ReadOnlyResults.List(vertexCover);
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

    /// <summary>
    /// Gets a minimum vertex cover with as many vertices as the matching has edges, in vertex insertion order, or
    /// <see langword="null"/> when the algorithm does not produce one.
    /// </summary>
    /// <remarks>
    /// Hopcroft-Karp sets it (König's theorem: in a bipartite graph a maximum matching and a minimum vertex cover have
    /// the same size). Every edge has an endpoint in the cover, so no matching can be larger: the cover is the
    /// certificate that the matching is maximum. Greedy matching leaves it <see langword="null"/>.
    /// </remarks>
    public IReadOnlyList<TVertex>? VertexCover { get; }
}
