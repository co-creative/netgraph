using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Visualization;

/// <summary>
/// The verdict a <see cref="GraphOverlay{TVertex, TEdge}"/> shows: a badge with the claim when the result holds, or
/// the violations, highlighted, when it does not.
/// </summary>
/// <remarks>
/// The page shows the verdict it is given and checks nothing itself. Build one from a library checker with
/// <see cref="From(VerificationResult{TVertex, TEdge})"/>, or from a verdict computed elsewhere, such as the
/// <c>verification</c> field of a <c>graph</c> tool payload, with the constructor.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class GraphOverlayVerification<TVertex, TEdge>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GraphOverlayVerification{TVertex, TEdge}"/> class.
    /// </summary>
    /// <param name="claim">What the result proves when it holds.</param>
    /// <param name="violations">The rules the result breaks; empty when it holds.</param>
    /// <exception cref="ArgumentNullException"><paramref name="violations"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="claim"/> is not a defined value.</exception>
    public GraphOverlayVerification(CertificateClaim claim, IEnumerable<GraphOverlayViolation<TVertex, TEdge>> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);
        if (!Enum.IsDefined(claim))
        {
            throw new ArgumentOutOfRangeException(nameof(claim), claim, "Unknown claim.");
        }

        Claim = claim;
        Violations = violations.ToArray().AsReadOnly();
    }

    /// <summary>Gets a value indicating whether the result holds: <see langword="true"/> exactly when <see cref="Violations"/> is empty.</summary>
    public bool IsValid => Violations.Count == 0;

    /// <summary>Gets what the result proves when it holds.</summary>
    public CertificateClaim Claim { get; }

    /// <summary>Gets the rules the result breaks.</summary>
    public IReadOnlyList<GraphOverlayViolation<TVertex, TEdge>> Violations { get; }

    /// <summary>Creates the verdict of a library checker.</summary>
    /// <param name="result">The checker's result, such as the one <c>MaxFlowResult.Verify</c> returns.</param>
    /// <returns>The same claim, with every violation's message, vertices and edges.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    public static GraphOverlayVerification<TVertex, TEdge> From(VerificationResult<TVertex, TEdge> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new(
            result.Claim,
            result.Violations.Select(violation => new GraphOverlayViolation<TVertex, TEdge>(violation.Message, violation.Vertices, violation.Edges)));
    }
}

/// <summary>One rule a result breaks, with the vertices and edges the page highlights for it.</summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class GraphOverlayViolation<TVertex, TEdge>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GraphOverlayViolation{TVertex, TEdge}"/> class.
    /// </summary>
    /// <param name="message">What fails, with the values involved.</param>
    /// <param name="vertices">The vertices involved.</param>
    /// <param name="edges">The edges involved.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public GraphOverlayViolation(string message, IEnumerable<TVertex> vertices, IEnumerable<TEdge> edges)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(edges);

        Message = message;
        Vertices = vertices.ToArray().AsReadOnly();
        Edges = edges.ToArray().AsReadOnly();
    }

    /// <summary>Gets what fails, with the values involved.</summary>
    public string Message { get; }

    /// <summary>Gets the vertices involved.</summary>
    public IReadOnlyList<TVertex> Vertices { get; }

    /// <summary>Gets the edges involved.</summary>
    public IReadOnlyList<TEdge> Edges { get; }
}
