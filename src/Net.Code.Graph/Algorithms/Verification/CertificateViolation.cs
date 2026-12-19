namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>
/// One rule that a certificate breaks, with the vertices and edges involved.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class CertificateViolation<TVertex, TEdge>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateViolation{TVertex, TEdge}"/> class.
    /// </summary>
    /// <param name="kind">The rule that is broken.</param>
    /// <param name="message">A description of the violation, with the values that fail.</param>
    /// <param name="vertices">The vertices involved.</param>
    /// <param name="edges">The edges involved.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    internal CertificateViolation(CertificateViolationKind kind, string message, IReadOnlyList<TVertex> vertices, IReadOnlyList<TEdge> edges)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(edges);

        Kind = kind;
        Message = message;
        Vertices = ReadOnlyResults.List(vertices.ToArray());
        Edges = ReadOnlyResults.List(edges.ToArray());
    }

    /// <summary>Gets the rule that is broken.</summary>
    public CertificateViolationKind Kind { get; }

    /// <summary>Gets a description of the violation, with the values that fail.</summary>
    public string Message { get; }

    /// <summary>Gets the vertices involved.</summary>
    public IReadOnlyList<TVertex> Vertices { get; }

    /// <summary>Gets the edges involved.</summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <inheritdoc/>
    public override string ToString() => $"{Kind}: {Message}";
}
