namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>Paths resolve against the root and never leave it; nothing is written without permission, nor overwritten without <c>force</c>.</summary>
public sealed class McpFileAccessTests : IDisposable
{
    private const string Graph = "digraph { a -> b [weight=1] }";

    private readonly TempDirectory _outside = new();
    private readonly string _root;

    public McpFileAccessTests()
    {
        _root = Path.Combine(_outside.Path, "root");
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "graph.dot"), Graph);
        File.WriteAllText(Path.Combine(_outside.Path, "secret.dot"), Graph);
    }

    public void Dispose() => _outside.Dispose();

    [Theory]
    [InlineData("../secret.dot")]
    [InlineData("sub/../../secret.dot")]
    [InlineData("../../secrets/graph.dot")]
    public async Task A_path_outside_the_root_is_refused_without_reading_it(string path)
    {
        var tools = McpTestSupport.Tools(_root);

        var result = await tools.CallAsync("inspect", $$"""{ "path": "{{path}}" }""");

        Assert.True(result.IsError);
        Assert.Contains("is outside the root", result.Payload()["error"]!["message"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_absolute_path_outside_the_root_is_refused()
    {
        var tools = McpTestSupport.Tools(_root);
        var secret = Path.Combine(_outside.Path, "secret.dot").Replace("\\", "\\\\", StringComparison.Ordinal);

        var result = await tools.CallAsync("inspect", $$"""{ "path": "{{secret}}" }""");

        Assert.Contains("is outside the root", result.Payload()["error"]!["message"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_path_inside_the_root_is_read()
    {
        var tools = McpTestSupport.Tools(_root);

        var result = await tools.CallAsync("inspect", """{ "path": "graph.dot" }""");

        Assert.NotEqual(true, result.IsError);
        Assert.Equal(2, result.Payload()["vertexCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task A_link_that_leads_outside_the_root_is_refused()
    {
        var link = Path.Combine(_root, "escape");
        try
        {
            Directory.CreateSymbolicLink(link, _outside.Path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            // Creating links needs a privilege some machines lack; the resolution is covered on the machines that have it.
            return;
        }

        var tools = McpTestSupport.Tools(_root);

        var result = await tools.CallAsync("inspect", """{ "path": "escape/secret.dot" }""");

        Assert.Contains("is outside the root", result.Payload()["error"]!["message"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_allow_write_there_is_no_view_tool()
    {
        var tools = McpTestSupport.Tools(_root);

        Assert.DoesNotContain(tools.Tools, tool => tool.Name == "view");
        await Assert.ThrowsAsync<ModelContextProtocol.McpProtocolException>(() => tools.CallAsync("view", """{ "path": "graph.dot", "output": "graph.html" }"""));
        Assert.Equal(["graph.dot"], Directory.GetFiles(_root).Select(Path.GetFileName));
    }

    [Fact]
    public async Task View_writes_the_page_under_the_root_with_overlays()
    {
        var tools = McpTestSupport.Tools(_root, allowWrite: true);
        var (_, overlay) = await McpTestSupport.CliAsync(Graph, "run", "shortest-path", "--input", "-", "--source", "a", "--target", "b", "--json");

        var result = await tools.CallAsync("view", new System.Text.Json.Nodes.JsonObject
        {
            ["path"] = "graph.dot",
            ["output"] = "views/graph.html",
            ["overlays"] = new System.Text.Json.Nodes.JsonArray(overlay),
        }.ToJsonString());

        Assert.NotEqual(true, result.IsError);
        Assert.True(File.Exists(Path.Combine(_root, "views", "graph.html")));
        Assert.Equal(Path.Combine(_root, "views", "graph.html"), result.Payload()["outputPath"]!.GetValue<string>());
    }

    [Fact]
    public async Task View_does_not_overwrite_a_file_unless_forced()
    {
        File.WriteAllText(Path.Combine(_root, "graph.html"), "mine");
        var tools = McpTestSupport.Tools(_root, allowWrite: true);

        var refused = await tools.CallAsync("view", """{ "path": "graph.dot", "output": "graph.html" }""");
        Assert.True(refused.IsError);
        Assert.Equal("mine", File.ReadAllText(Path.Combine(_root, "graph.html")));

        var forced = await tools.CallAsync("view", """{ "path": "graph.dot", "output": "graph.html", "force": true }""");
        Assert.NotEqual(true, forced.IsError);
        Assert.NotEqual("mine", File.ReadAllText(Path.Combine(_root, "graph.html")));
    }

    [Fact]
    public async Task View_refuses_an_output_outside_the_root()
    {
        var tools = McpTestSupport.Tools(_root, allowWrite: true);

        var result = await tools.CallAsync("view", """{ "path": "graph.dot", "output": "../page.html" }""");

        Assert.True(result.IsError);
        Assert.False(File.Exists(Path.Combine(_outside.Path, "page.html")));
    }
}
