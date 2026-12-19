using System.Text.Json.Serialization;

namespace Net.Code.Graph.Tool.Json;

/// <summary>What a command writes to standard output with <c>--json</c> when it fails.</summary>
internal sealed record ErrorPayload : CliPayload
{
    public required ErrorDetail Error { get; init; }
}

/// <summary>A failure: its kind, the process exit code, the message and, where the tool knows one, the next step.</summary>
/// <param name="Code">
/// The kind of failure: <c>usage-error</c>, <c>io-error</c>, <c>graph-parse-error</c>, <c>algorithm-error</c>,
/// <c>dependency-missing</c> or <c>runtime-error</c>.
/// </param>
/// <param name="ExitCode">The exit code of the process.</param>
/// <param name="Message">The message, as written to standard error.</param>
/// <param name="Hint">A sentence naming the next step, or <see langword="null"/>.</param>
internal sealed record ErrorDetail(string Code, int ExitCode, string Message, string? Hint)
{
    /// <summary>Where in the input a parse error is, when the reader knows it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ErrorLocation? Location { get; init; }
}

/// <summary>A place in the input text, one-based.</summary>
internal sealed record ErrorLocation(int Line, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Column = null);
