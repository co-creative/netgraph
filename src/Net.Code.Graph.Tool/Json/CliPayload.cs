using System.Text.Json.Serialization;

namespace Net.Code.Graph.Tool.Json;

/// <summary>
/// The fields every <c>--json</c> payload starts with: the contract version and the command that wrote it. Fields are
/// only added within a version; a removed, renamed or retyped field needs a new <see cref="SchemaVersion"/>.
/// </summary>
internal abstract record CliPayload
{
    /// <summary>The version of the payload contract that the tool writes.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>The version of the payload contract, <see cref="CurrentSchemaVersion"/>.</summary>
    [JsonPropertyOrder(-2)]
    public int SchemaVersion { get; } = CurrentSchemaVersion;

    /// <summary>The command that wrote the payload, such as <c>run shortest-path</c>.</summary>
    [JsonPropertyOrder(-1)]
    public string Command { get; init; } = string.Empty;

    /// <summary>A copy of this payload, stamped with the command that writes it.</summary>
    public CliPayload ForCommand(string command) => this with { Command = command };
}
