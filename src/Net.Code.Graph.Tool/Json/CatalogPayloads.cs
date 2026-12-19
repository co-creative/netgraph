using System.Text.Json.Nodes;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.Tool.Json;

/// <summary>The payload of <c>graph questions</c>: the catalogue's questions, or the one question asked for.</summary>
internal sealed record QuestionsPayload : CliPayload
{
    /// <summary>The version of the catalogue's format, as in <c>docs/questions.json</c>.</summary>
    public required int Version { get; init; }

    /// <summary>The questions, each as <c>docs/questions.json</c> lists it.</summary>
    public required IReadOnlyList<Question> Questions { get; init; }
}

/// <summary>
/// The payload of <c>graph solve</c>: the facts measured, the choice with its reasons, the rejected candidates, and
/// the result of the equivalent <c>graph run</c> command with its verification.
/// </summary>
internal sealed record SolvePayload : CliPayload
{
    /// <summary>The key of the question, such as <c>shortest-path</c>.</summary>
    public required string Question { get; init; }

    /// <summary>The facts the question's rules measured; the others are not written.</summary>
    public required MeasuredFacts Facts { get; init; }

    public required SolveChoice Choice { get; init; }

    /// <summary>Every other candidate of the question, with the reason it was not chosen.</summary>
    public required IReadOnlyList<Rejection> Rejected { get; init; }

    /// <summary>
    /// The payload of <see cref="SolveChoice.RunCommand"/> without its <c>schemaVersion</c> and <c>command</c>, as that
    /// command's schema describes it; <see langword="null"/> with <c>--explain-only</c>.
    /// </summary>
    public required JsonObject? Result { get; init; }

    /// <summary>What the checker of the result found; <see langword="null"/> when the command has none, or with <c>--no-verify</c> or <c>--explain-only</c>.</summary>
    public required VerificationPayload? Verification { get; init; }

    public required SolveLinks Links { get; init; }
}

/// <summary>The candidate <c>graph solve</c> chose, why, and the <c>graph run</c> command line that runs it.</summary>
/// <param name="Algorithm">The candidate's algorithm name, such as <c>dijkstra</c>.</param>
/// <param name="Reasons">Sentences that cite the facts and rules behind the choice, the deciding one first.</param>
/// <param name="RunCommand">The equivalent <c>graph run</c> command line; with <c>--json</c> it prints <see cref="SolvePayload.Result"/>.</param>
internal sealed record SolveChoice(string Algorithm, IReadOnlyList<string> Reasons, string RunCommand);

/// <summary>Where to read about a question and try it.</summary>
/// <param name="Docs">The course chapter and the library page on the documentation site.</param>
/// <param name="Playground">The playground with the question asked, when the input is a sample of the documentation; otherwise <see langword="null"/>.</param>
internal sealed record SolveLinks(IReadOnlyList<string> Docs, string? Playground);
