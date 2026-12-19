namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>
/// The outcome of checking an algorithm's certificate against a graph: whether it holds, what it proves, and what
/// fails when it does not.
/// </summary>
/// <remarks>
/// A checker never throws for an invalid certificate; it reports every rule it finds broken in
/// <see cref="Violations"/>. <see cref="IsValid"/> is <see langword="true"/> exactly when there are none.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class VerificationResult<TVertex, TEdge>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VerificationResult{TVertex, TEdge}"/> class.
    /// </summary>
    /// <param name="claim">What the certificate proves when it holds.</param>
    /// <param name="violations">The rules the certificate breaks; empty when it holds.</param>
    /// <exception cref="ArgumentNullException"><paramref name="violations"/> is <see langword="null"/>.</exception>
    internal VerificationResult(CertificateClaim claim, IReadOnlyList<CertificateViolation<TVertex, TEdge>> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);

        Claim = claim;
        Violations = ReadOnlyResults.List(violations.ToArray());
    }

    /// <summary>Gets a value indicating whether the certificate holds: <see langword="true"/> exactly when <see cref="Violations"/> is empty.</summary>
    public bool IsValid => Violations.Count == 0;

    /// <summary>Gets what the certificate proves when it holds.</summary>
    public CertificateClaim Claim { get; }

    /// <summary>Gets the rules the certificate breaks, in the order the checker found them.</summary>
    public IReadOnlyList<CertificateViolation<TVertex, TEdge>> Violations { get; }

    /// <inheritdoc/>
    public override string ToString() =>
        IsValid ? $"Verified: {Claim}" : $"Not verified ({Claim}): {Violations.Count} violation(s); {Violations[0].Message}";
}
