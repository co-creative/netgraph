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
