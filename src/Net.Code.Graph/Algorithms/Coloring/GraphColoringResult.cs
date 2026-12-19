using Net.Code.Graph.Algorithms.Verification;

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

    /// <summary>
    /// Checks this coloring against <paramref name="graph"/> in O(V + E): every vertex has a color between 0 and
    /// <see cref="ColorCount"/> - 1, and adjacent vertices have different colors.
    /// </summary>
    /// <remarks>
    /// The claim is <see cref="CertificateClaim.Feasible"/>, never <see cref="CertificateClaim.Optimal"/>: a proper
    /// coloring does not prove that fewer colors are impossible.
    /// </remarks>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to check against.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    public VerificationResult<TVertex, TEdge> Verify<TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TEdge : IEdge<TVertex> =>
        MatchingChecker.CheckColoring(this, CheckGraph<TVertex, TEdge>.Of(graph));
}
