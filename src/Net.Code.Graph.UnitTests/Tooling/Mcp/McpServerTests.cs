using System.Text.Json;
using ModelContextProtocol.Protocol;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary><c>graph mcp</c>: the handshake, the tool list, and nothing but protocol messages on the output.</summary>
public sealed class McpServerTests : IDisposable
{
    private static readonly string[] ReadOnlyTools = ["questions", "inspect", "solve", "run", "verify", "convert", "generate", "schema"];

    private readonly TempDirectory _root = new();

    public void Dispose() => _root.Dispose();

    [Test]
    public async Task A_client_connects_and_lists_the_tools_each_with_an_input_schema_and_a_description()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        var tools = await mcp.Client.ListToolsAsync();

        await Assert.That(mcp.Client.ServerInfo!.Name).IsEqualTo("graph");
        await Assert.That(tools.Select(tool => tool.Name).Order()).IsEquivalentTo(ReadOnlyTools.Order(), CollectionOrdering.Matching);
        foreach (var tool in tools)
        {
            await Assert.That(tool.ProtocolTool.InputSchema.GetProperty("type").GetString()).IsEqualTo("object");
            await Assert.That(tool.Description.Length > 40).IsTrue().Because($"'{tool.Name}' needs a description that says when to use it.");
        }
    }

    [Test]
    public async Task View_is_listed_only_when_writing_is_allowed()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path, allowWrite: true));

        var tools = await mcp.Client.ListToolsAsync();

        await Assert.That(tools).Contains(tool => tool.Name == "view");
        await Assert.That(tools.Single(tool => tool.Name == "view").ProtocolTool.Annotations!.ReadOnlyHint).IsFalse();
    }

    [Test]
    public async Task The_run_tool_lists_every_algorithm_of_the_command_tree()
    {
        var tools = McpTestSupport.Tools(_root.Path);
        var run = tools.Tools.Single(tool => tool.Name == "run");
        var algorithms = run.InputSchema.GetProperty("properties").GetProperty("algorithm").GetProperty("enum").EnumerateArray().Select(value => value.GetString()!);

        var tree = tools.CommandTree.Subcommands.Single(command => command.Name == "run").Subcommands.Select(command => command.Name);

        await Assert.That(algorithms).IsEquivalentTo(tree, CollectionOrdering.Matching);
        await Assert.That(run.Description).Contains("- shortest-path: source*, target*, algorithm=dijkstra, weight-key=weight, heuristic-key");
    }

    [Test]
    public async Task Output_holds_only_protocol_messages_and_the_server_stops_when_input_closes()
    {
        var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));
        await using (mcp.ConfigureAwait(false))
        {
            await mcp.Client.CallToolAsync("solve", new Dictionary<string, object?> { ["question"] = "order", ["graph"] = "digraph { a -> b; b -> c }" });
            await mcp.Client.CallToolAsync("run", new Dictionary<string, object?> { ["algorithm"] = "pagerank", ["graph"] = "not a graph" });

            await mcp.CloseInputAsync();

            await Assert.That(mcp.ServerLines).IsNotEmpty();
            foreach (var line in mcp.ServerLines)
            {
                using var message = JsonDocument.Parse(line);
                await Assert.That(message.RootElement.GetProperty("jsonrpc").GetString()).IsEqualTo("2.0");
            }
        }
    }

    [Test]
    public async Task A_tool_result_carries_the_payload_as_structured_content_and_as_text()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        var result = await mcp.Client.CallToolAsync("inspect", new Dictionary<string, object?> { ["graph"] = "digraph { a -> b }" });

        await Assert.That(result.IsError).IsNotEqualTo(true);
        await Assert.That(result.StructuredContent!.Value.GetProperty("vertexCount").GetInt32()).IsEqualTo(2);
        var text = await Assert.That((await Assert.That(result.Content).HasSingleItem())).IsTypeOf<TextContentBlock>();
        await Assert.That(JsonDocument.Parse(text!.Text).RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(2);
    }

    [Test]
    public async Task An_unknown_tool_is_a_protocol_error()
    {
        var tools = McpTestSupport.Tools(_root.Path);

        await Assert.ThrowsExactlyAsync<ModelContextProtocol.McpProtocolException>(() => tools.CallAsync("view", "{}"));
    }

    [Test]
    [Arguments("mcp --max-vertices 0", "--max-vertices")]
    [Arguments("mcp --timeout 0", "--timeout")]
    [Arguments("mcp --root does-not-exist", "root directory")]
    public async Task Invalid_server_options_are_usage_errors_on_standard_error(string arguments, string expected)
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(arguments.Split(' '), console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.OutputLines).IsEmpty();
        await Assert.That(console.ErrorText).Contains(expected);
    }

    [Test]
    public async Task The_mcp_command_has_no_json_payload_and_no_schema()
    {
        var tools = McpTestSupport.Tools(_root.Path);

        await Assert.That(Net.Code.Graph.Tool.Json.CliSchemas.Names(tools.CommandTree)).DoesNotContain("mcp");
        await Assert.That(tools.CommandTree.Subcommands).Contains(command => command.Name == "mcp");
    }
}
