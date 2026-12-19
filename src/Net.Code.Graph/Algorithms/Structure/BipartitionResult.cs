using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Algorithms.Structure;

/// <summary>
/// The result of a bipartiteness test: the two sides of an undirected graph, or an odd cycle that proves there are none.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class BipartitionResult<TVertex>
    where TVertex : notnull
{
    internal BipartitionResult(bool isBipartite, IReadOnlyList<TVertex> left, IReadOnlyList<TVertex> right, IReadOnlyList<TVertex> oddCycle)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(oddCycle);

        IsBipartite = isBipartite;
        Left = ReadOnlyResults.List(left);
        Right = ReadOnlyResults.List(right);
        OddCycle = ReadOnlyResults.List(oddCycle);
    }

    /// <summary>Gets a value indicating whether the vertices split into two sides with every edge joining the sides.</summary>
    public bool IsBipartite { get; }

    /// <summary>
    /// Gets the left side, in vertex insertion order: the first vertex of every connected component and the vertices
    /// at an even distance from it. Empty when the graph is not bipartite.
    /// </summary>
    public IReadOnlyList<TVertex> Left { get; }

    /// <summary>Gets the right side, in vertex insertion order. Empty when the graph is not bipartite.</summary>
    public IReadOnlyList<TVertex> Right { get; }

    /// <summary>
    /// Gets the vertices of one cycle of odd length, in order: each vertex is adjacent to the next, and the last one to
    /// the first. A self-loop gives one vertex. Empty when the graph is bipartite.
    /// </summary>
    /// <remarks>This is the witness that the graph is not bipartite: no two-coloring survives an odd cycle.</remarks>
    public IReadOnlyList<TVertex> OddCycle { get; }

    /// <summary>
    /// Checks this result against <paramref name="graph"/> in O(V + E).
    /// </summary>
    /// <remarks>
    /// For a bipartite result it checks that <see cref="Left"/> and <see cref="Right"/> partition the vertices and that
    /// every edge joins the two sides, and claims <see cref="CertificateClaim.Optimal"/>. Otherwise it checks that
    /// <see cref="OddCycle"/> is a closed walk of odd length along edges of the graph, and claims
    /// <see cref="CertificateClaim.Witnessed"/>.
    /// </remarks>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to check against.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    public VerificationResult<TVertex, TEdge> Verify<TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TEdge : IEdge<TVertex> =>
        BipartitionChecker.Check(this, CheckGraph<TVertex, TEdge>.Of(graph));
}
