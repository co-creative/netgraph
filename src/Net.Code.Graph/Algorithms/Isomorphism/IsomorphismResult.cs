using System.Collections.ObjectModel;
using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Algorithms.Isomorphism;

/// <summary>
/// Result of an isomorphism test between two graphs: whether they are isomorphic, and if so one vertex mapping.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class IsomorphismResult<TVertex>
    where TVertex : notnull
{
    internal IsomorphismResult(IReadOnlyDictionary<TVertex, TVertex>? mapping)
    {
        IsIsomorphic = mapping is not null;
        Mapping = mapping ?? ReadOnlyDictionary<TVertex, TVertex>.Empty;
    }

    /// <summary>
    /// Gets a value indicating whether the two graphs are isomorphic.
    /// </summary>
    public bool IsIsomorphic { get; }

    /// <summary>
    /// Gets the mapping from each vertex of the first graph to a vertex of the second graph, keyed in the first
    /// graph's vertex insertion order. The mapping is a bijection that carries every edge of the first graph onto an
    /// edge of the second, with equal multiplicity. Empty when the graphs are not isomorphic.
    /// </summary>
    public IReadOnlyDictionary<TVertex, TVertex> Mapping { get; }

    /// <summary>
    /// Checks this result against the two directed graphs it compared, in O(V + E).
    /// </summary>
    /// <remarks>
    /// When <see cref="IsIsomorphic"/> is <see langword="true"/>, it checks that <see cref="Mapping"/> is a bijection
    /// from the vertices of <paramref name="graph"/> onto those of <paramref name="other"/> that carries the edges of
    /// each graph onto edges of the other, parallel edges counted, and claims <see cref="CertificateClaim.Witnessed"/>.
    /// "Not isomorphic" has no short certificate: the result is then not valid, with claim
    /// <see cref="CertificateClaim.Unverifiable"/> and one <see cref="CertificateViolationKind.NoCertificate"/> violation.
    /// </remarks>
    /// <typeparam name="TEdge">The edge type of the first graph.</typeparam>
    /// <typeparam name="TOtherEdge">The edge type of the second graph.</typeparam>
    /// <param name="graph">The first graph, whose vertices are the keys of <see cref="Mapping"/>.</param>
    /// <param name="other">The second graph, whose vertices are the values of <see cref="Mapping"/>.</param>
    /// <returns>The verification result; violations name vertices and edges of <paramref name="graph"/>, or vertices of <paramref name="other"/> that have no preimage.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="other"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A graph does not contain a vertex of the mapping.</exception>
    public VerificationResult<TVertex, TEdge> Verify<TEdge, TOtherEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph, IReadOnlyDirectedGraph<TVertex, TOtherEdge> other)
        where TEdge : IEdge<TVertex>
        where TOtherEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(other);
        return IsomorphismChecker.Check(this, CheckGraph<TVertex, TEdge>.Of(graph), CheckGraph<TVertex, TOtherEdge>.Of(other));
    }

    /// <summary>
    /// Checks this result against the two undirected graphs it compared, in O(V + E).
    /// </summary>
    /// <remarks>
    /// When <see cref="IsIsomorphic"/> is <see langword="true"/>, it checks that <see cref="Mapping"/> is a bijection
    /// that carries the edges of each graph onto edges of the other, parallel edges counted, and claims
    /// <see cref="CertificateClaim.Witnessed"/>. "Not isomorphic" has no short certificate: the result is then not
    /// valid, with claim <see cref="CertificateClaim.Unverifiable"/>.
    /// </remarks>
    /// <typeparam name="TEdge">The edge type of the first graph.</typeparam>
    /// <typeparam name="TOtherEdge">The edge type of the second graph.</typeparam>
    /// <param name="graph">The first graph, whose vertices are the keys of <see cref="Mapping"/>.</param>
    /// <param name="other">The second graph, whose vertices are the values of <see cref="Mapping"/>.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="other"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A graph does not contain a vertex of the mapping.</exception>
    public VerificationResult<TVertex, TEdge> Verify<TEdge, TOtherEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph, IReadOnlyUndirectedGraph<TVertex, TOtherEdge> other)
        where TEdge : IEdge<TVertex>
        where TOtherEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(other);
        return IsomorphismChecker.Check(this, CheckGraph<TVertex, TEdge>.Of(graph), CheckGraph<TVertex, TOtherEdge>.Of(other));
    }
}
