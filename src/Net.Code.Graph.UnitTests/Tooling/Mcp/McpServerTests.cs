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

    [Fact]
    public async Task A_client_connects_and_lists_the_tools_each_with_an_input_schema_and_a_description()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        var tools = await mcp.Client.ListToolsAsync();

        Assert.Equal("graph", mcp.Client.ServerInfo!.Name);
        Assert.Equal(ReadOnlyTools.Order(), tools.Select(tool => tool.Name).Order());
        Assert.All(tools, tool =>
        {
            Assert.Equal("object", tool.ProtocolTool.InputSchema.GetProperty("type").GetString());
            Assert.True(tool.Description.Length > 40, $"'{tool.Name}' needs a description that says when to use it.");
        });
    }

    [Fact]
    public async Task View_is_listed_only_when_writing_is_allowed()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path, allowWrite: true));

        var tools = await mcp.Client.ListToolsAsync();

        Assert.Contains(tools, tool => tool.Name == "view");
        Assert.False(tools.Single(tool => tool.Name == "view").ProtocolTool.Annotations!.ReadOnlyHint);
    }

    [Fact]
    public async Task The_run_tool_lists_every_algorithm_of_the_command_tree()
    {
        var tools = McpTestSupport.Tools(_root.Path);
        var run = tools.Tools.Single(tool => tool.Name == "run");
        var algorithms = run.InputSchema.GetProperty("properties").GetProperty("algorithm").GetProperty("enum").EnumerateArray().Select(value => value.GetString());

        var tree = tools.CommandTree.Subcommands.Single(command => command.Name == "run").Subcommands.Select(command => command.Name);

        Assert.Equal(tree, algorithms);
        Assert.Contains("- shortest-path: source*, target*, algorithm=dijkstra, weight-key=weight, heuristic-key", run.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Output_holds_only_protocol_messages_and_the_server_stops_when_input_closes()
    {
        var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));
        await using (mcp.ConfigureAwait(false))
        {
            await mcp.Client.CallToolAsync("solve", new Dictionary<string, object?> { ["question"] = "order", ["graph"] = "digraph { a -> b; b -> c }" });
            await mcp.Client.CallToolAsync("run", new Dictionary<string, object?> { ["algorithm"] = "pagerank", ["graph"] = "not a graph" });

            await mcp.CloseInputAsync();

            Assert.NotEmpty(mcp.ServerLines);
            Assert.All(mcp.ServerLines, line =>
            {
                using var message = JsonDocument.Parse(line);
                Assert.Equal("2.0", message.RootElement.GetProperty("jsonrpc").GetString());
            });
        }
    }

    [Fact]
    public async Task A_tool_result_carries_the_payload_as_structured_content_and_as_text()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        var result = await mcp.Client.CallToolAsync("inspect", new Dictionary<string, object?> { ["graph"] = "digraph { a -> b }" });

        Assert.NotEqual(true, result.IsError);
        Assert.Equal(2, result.StructuredContent!.Value.GetProperty("vertexCount").GetInt32());
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content));
        Assert.Equal(2, JsonDocument.Parse(text.Text).RootElement.GetProperty("vertexCount").GetInt32());
    }

    [Fact]
    public async Task An_unknown_tool_is_a_protocol_error()
    {
        var tools = McpTestSupport.Tools(_root.Path);

        await Assert.ThrowsAsync<ModelContextProtocol.McpProtocolException>(() => tools.CallAsync("view", "{}"));
    }

    [Theory]
    [InlineData("mcp --max-vertices 0", "--max-vertices")]
    [InlineData("mcp --timeout 0", "--timeout")]
    [InlineData("mcp --root does-not-exist", "root directory")]
    public async Task Invalid_server_options_are_usage_errors_on_standard_error(string arguments, string expected)
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(arguments.Split(' '), console, new FakeProcessRunner());

        Assert.Equal(1, exitCode);
        Assert.Empty(console.OutputLines);
        Assert.Contains(expected, console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public void The_mcp_command_has_no_json_payload_and_no_schema()
    {
        var tools = McpTestSupport.Tools(_root.Path);

        Assert.DoesNotContain("mcp", Net.Code.Graph.Tool.Json.CliSchemas.Names(tools.CommandTree));
        Assert.Contains(tools.CommandTree.Subcommands, command => command.Name == "mcp");
    }
}
