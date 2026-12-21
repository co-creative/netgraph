using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>Calls the tools directly, and runs the same command lines through the CLI to compare.</summary>
internal static class McpTestSupport
{
    public static GraphMcpOptions Options(string root, bool allowWrite = false, int maxVertices = GraphMcpOptions.DefaultMaxVertices, TimeSpan? timeout = null) =>
        new(root, allowWrite, maxVertices, timeout ?? TimeSpan.FromSeconds(30));

    public static GraphMcpTools Tools(string root, bool allowWrite = false) => new(Options(root, allowWrite), new FakeProcessRunner());

    /// <summary>Calls a tool with arguments given as one JSON object.</summary>
    public static Task<CallToolResult> CallAsync(this GraphMcpTools tools, string name, string arguments, CancellationToken cancellationToken = default)
    {
        using var document = JsonDocument.Parse(arguments);
        var values = document.RootElement.EnumerateObject().ToDictionary(property => property.Name, property => property.Value.Clone());
        return tools.CallAsync(name, values, cancellationToken);
    }

    /// <summary>The structured content of a result as a node.</summary>
    public static JsonObject Payload(this CallToolResult result) =>
        JsonNode.Parse(result.StructuredContent!.Value.GetRawText())!.AsObject();

    /// <summary>The <c>--json</c> output of a command line, with <paramref name="standardInput"/> on standard input.</summary>
    public static async Task<(int ExitCode, JsonObject Payload)> CliAsync(string? standardInput, params string[] arguments)
    {
        var console = new RecordingConsole { Input = new StringReader(standardInput ?? string.Empty) };
        var exitCode = await GraphCli.RunAsync(arguments, console, new FakeProcessRunner()).ConfigureAwait(false);
        return (exitCode, JsonNode.Parse(console.OutputText)!.AsObject());
    }

    public static async Task AssertSameJson(JsonNode expected, JsonNode actual) =>
        await Assert.That(JsonNode.DeepEquals(expected, actual)).IsTrue().Because($"Expected:\n{expected.ToJsonString()}\nActual:\n{actual.ToJsonString()}");
}
