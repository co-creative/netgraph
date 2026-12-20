using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using Net.Code.Graph.Algorithms.Matching;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.Tool.Json;

/// <summary>
/// A payload of a <c>run</c> command that can check its result: with <c>--verify</c> it carries the evidence and the
/// verdict of the checker; without it, neither field is written.
/// </summary>
/// <typeparam name="TCertificate">The evidence of the command.</typeparam>
internal abstract record VerifiablePayload<TCertificate> : CliPayload, IVerifiedPayload
    where TCertificate : class
{
    /// <summary>The evidence the checker used, with edges as <see cref="EdgeReference"/>s; written only with <c>--verify</c>.</summary>
    [JsonPropertyOrder(1)]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TCertificate? Certificate { get; init; }

    /// <summary>What the checker found; written only with <c>--verify</c>.</summary>
    [JsonPropertyOrder(2)]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public VerificationPayload? Verification { get; init; }
}

/// <summary>A payload that may carry the verdict of a checker, whatever its certificate.</summary>
internal interface IVerifiedPayload
{
    /// <summary>What the checker found; <see langword="null"/> without <c>--verify</c>.</summary>
    VerificationPayload? Verification { get; }
}

/// <summary>The verdict of a checker: whether the certificate holds, what it proves, and every violation found.</summary>
/// <param name="Valid">Whether the certificate holds: <see langword="true"/> exactly when there are no violations.</param>
/// <param name="Claim">What a valid certificate proves: <c>optimal</c>, <c>feasible</c>, <c>witnessed</c> or <c>unverifiable</c>.</param>
/// <param name="Violations">Every violation the checker found.</param>
internal sealed record VerificationPayload(bool Valid, string Claim, IReadOnlyList<ViolationPayload> Violations)
{
    /// <summary>The kind of violation the tool reports itself: a path-only algorithm's path that disagrees with the certificate.</summary>
    public const string PathCostKind = "path-cost";

    /// <summary>Every value of <see cref="Claim"/>.</summary>
    public static IReadOnlyList<string> Claims { get; } = [.. Enum.GetValues<CertificateClaim>().Select(claim => Name(claim))];

    /// <summary>Every value of <see cref="ViolationPayload.Kind"/>: the library's kinds and <see cref="PathCostKind"/>.</summary>
    public static IReadOnlyList<string> Kinds { get; } =
        [.. Enum.GetValues<CertificateViolationKind>().Select(kind => Name(kind)), PathCostKind];

    /// <summary>
    /// The verdict of a library checker, its edges turned into references, with violations the tool found itself
    /// appended.
    /// </summary>
    public static VerificationPayload From(
        VerificationResult<string, AttributedEdge> result,
        IReadOnlyDictionary<AttributedEdge, EdgeReference> references,
        params IReadOnlyList<ViolationPayload> additional)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(references);

        ViolationPayload[] violations =
        [
            .. result.Violations.Select(violation => new ViolationPayload(
                Name(violation.Kind),
                violation.Message,
                [.. violation.Vertices],
                [.. violation.Edges.Select(edge => references[edge])])),
            .. additional,
        ];
        return new VerificationPayload(violations.Length == 0, Name(result.Claim), violations);
    }

    /// <summary>
    /// The verdict of the assignment checker. A violation names cells of the matrix as edges from the row name to the
    /// column name, with the cell's row-major position as <see cref="EdgeReference.Index"/>.
    /// </summary>
    public static VerificationPayload From(
        VerificationResult<int, AssignmentCell> result,
        IReadOnlyList<string> rows,
        IReadOnlyList<string> columns)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(columns);

        ViolationPayload[] violations =
        [
            .. result.Violations.Select(violation => new ViolationPayload(
                Name(violation.Kind),
                violation.Message,
                [],
                [.. violation.Edges.Select(cell => new EdgeReference(rows[cell.Row], columns[cell.Column], (cell.Row * columns.Count) + cell.Column))])),
        ];
        return new VerificationPayload(violations.Length == 0, Name(result.Claim), violations);
    }

    /// <summary>The one line text output adds: the verdict, and the first violation when there is one.</summary>
    public string Summary() =>
        Valid
            ? $"verification: valid ({Claim})"
            : $"verification: invalid ({Claim}), {Violations.Count} violation{(Violations.Count == 1 ? string.Empty : "s")}: {Violations[0].Message}";

    private static string Name<TEnum>(TEnum value)
        where TEnum : struct, Enum =>
        JsonNamingPolicy.KebabCaseLower.ConvertName(value.ToString());
}

/// <summary>One violation of a certificate.</summary>
/// <param name="Kind">The rule that failed, in kebab case, such as <c>edge-constraint</c>.</param>
/// <param name="Message">What failed, with the values involved.</param>
/// <param name="Vertices">The vertices involved.</param>
/// <param name="Edges">The edges involved.</param>
internal sealed record ViolationPayload(string Kind, string Message, IReadOnlyList<string> Vertices, IReadOnlyList<EdgeReference> Edges);

/// <summary>
/// The certificate of <c>run shortest-path</c>: distances and parent edges from a single-source run, or a negative
/// cycle.
/// </summary>
internal sealed record ShortestPathCertificate
{
    /// <summary>The algorithm that produced the certificate: <c>dijkstra</c> (also for <c>astar</c> and <c>bidirectional</c>) or <c>bellman-ford</c>.</summary>
    public required string Algorithm { get; init; }

    public required string Source { get; init; }

    /// <summary>The distance from the source to every reached vertex; empty when there is a negative cycle.</summary>
    public required ImmutableSortedDictionary<string, double> Distances { get; init; }

    /// <summary>The edge through which each reached vertex other than the source was reached.</summary>
    public required ImmutableSortedDictionary<string, EdgeReference> ParentEdges { get; init; }

    /// <summary>The edges of one negative cycle, in order; empty when there is none.</summary>
    public required IReadOnlyList<EdgeReference> NegativeCycle { get; init; }
}

/// <summary>The certificate of <c>run topological-sort</c>: the order, or one directed cycle.</summary>
internal sealed record TopologicalSortCertificate(IReadOnlyList<string> Order, IReadOnlyList<string> Cycle);

/// <summary>The certificate of <c>run components</c>: the position of each vertex's component in <c>components</c>.</summary>
internal sealed record ComponentsCertificate(ImmutableSortedDictionary<string, int> ComponentOf);

/// <summary>
/// The certificate of <c>run maximal-matching</c> and <c>run bipartite-matching</c>: the matched edges and, when the
/// algorithm sets one (Hopcroft–Karp does, the greedy matching does not), a vertex cover of equal size.
/// </summary>
internal sealed record MatchingCertificate(IReadOnlyList<EdgeReference> Matching, IReadOnlyList<string>? VertexCover);

/// <summary>The certificate of <c>run coloring</c>: the color of each vertex.</summary>
internal sealed record ColoringCertificate(ImmutableSortedDictionary<string, int> Colors);

/// <summary>The certificate of <c>run isomorphism</c>: the vertex of the second graph each vertex of the first maps to.</summary>
internal sealed record IsomorphismCertificate(ImmutableSortedDictionary<string, string> Mapping);

/// <summary>The certificate of <c>run bipartite</c>: the two sides, or one cycle of odd length.</summary>
internal sealed record BipartiteCertificate(IReadOnlyList<string> Left, IReadOnlyList<string> Right, IReadOnlyList<string> OddCycle);

/// <summary>
/// The payload of <c>graph verify</c>: the command whose payload was checked, and what the checker found when it
/// rebuilt the result from the payload's certificate.
/// </summary>
internal sealed record VerifyPayload : CliPayload
{
    /// <summary>The command that wrote the checked payload, such as <c>run shortest-path</c>.</summary>
    public required string VerifiedCommand { get; init; }

    /// <summary>What the checker found; the checked payload's own <c>verification</c> is not used.</summary>
    public required VerificationPayload Verification { get; init; }
}
