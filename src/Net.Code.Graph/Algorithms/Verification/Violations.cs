namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>Collects the violations a checker finds and turns them into a <see cref="VerificationResult{TVertex, TEdge}"/>.</summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
internal sealed class Violations<TVertex, TEdge>
{
    private readonly List<CertificateViolation<TVertex, TEdge>> _items = [];

    /// <summary>Gets a value indicating whether no violation was found so far.</summary>
    public bool IsEmpty => _items.Count == 0;

    /// <summary>Records a violation.</summary>
    public void Add(CertificateViolationKind kind, string message, TVertex[] vertices, TEdge[] edges) =>
        _items.Add(new CertificateViolation<TVertex, TEdge>(kind, message, vertices, edges));

    /// <summary>Builds the result.</summary>
    public VerificationResult<TVertex, TEdge> ToResult(CertificateClaim claim) => new(claim, _items);
}
