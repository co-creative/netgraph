using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Algorithms.Exact;

/// <summary>
/// The best coloring an exact search found, and what it proved about the fewest colors possible.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class ExactColoringResult<TVertex>
    where TVertex : notnull
{
    internal ExactColoringResult(IReadOnlyDictionary<TVertex, int> colors, int colorCount, int lowerBound, TVertex[] clique)
    {
        Colors = ReadOnlyResults.Dictionary(colors);
        ColorCount = colorCount;
        LowerBound = lowerBound;
        Clique = ReadOnlyResults.List(clique);
    }

    /// <summary>
    /// Gets the color of every vertex, a number from 0 to <see cref="ColorCount"/> - 1.
    /// </summary>
    public IReadOnlyDictionary<TVertex, int> Colors { get; }

    /// <summary>
    /// Gets the number of colors used.
    /// </summary>
    public int ColorCount { get; }

    /// <summary>
    /// Gets a number of colors that every coloring of the graph needs. It equals <see cref="ColorCount"/> when the
    /// coloring is proved to use the fewest colors.
    /// </summary>
    public int LowerBound { get; }

    /// <summary>
    /// Gets a value indicating whether the search proved that no coloring uses fewer colors. When it is
    /// <see langword="false"/>, a limit stopped the search first.
    /// </summary>
    public bool IsOptimal => LowerBound == ColorCount;

    /// <summary>
    /// Gets a clique the search found: vertices that are all adjacent to each other, so each needs its own color. It
    /// need not be a largest clique, and it can have fewer vertices than <see cref="LowerBound"/>.
    /// </summary>
    public IReadOnlyList<TVertex> Clique { get; }

    /// <summary>
    /// Gets the color of a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The color, or <c>-1</c> when the vertex is not present.</returns>
    public int GetColor(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return Colors.TryGetValue(vertex, out var color) ? color : -1;
    }

    /// <summary>
    /// Checks this coloring and its <see cref="Clique"/> against <paramref name="graph"/>: every vertex has a color,
    /// adjacent vertices have different colors, and the vertices of the clique are all adjacent.
    /// </summary>
    /// <remarks>
    /// The claim is <see cref="CertificateClaim.Optimal"/> when the clique has <see cref="ColorCount"/> vertices, which
    /// proves that fewer colors are impossible, and <see cref="CertificateClaim.Feasible"/> otherwise: a search can
    /// prove an answer optimal by trying everything else, and that leaves no evidence short enough to check.
    /// </remarks>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to check against.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    public VerificationResult<TVertex, TEdge> Verify<TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TEdge : IEdge<TVertex> =>
        MatchingChecker.CheckColoring(Colors, ColorCount, Clique, CheckGraph<TVertex, TEdge>.Of(graph));
}
