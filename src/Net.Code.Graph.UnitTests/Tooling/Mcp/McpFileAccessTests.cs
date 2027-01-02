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

    [Test]
    [Arguments("../secret.dot")]
    [Arguments("sub/../../secret.dot")]
    [Arguments("../../secrets/graph.dot")]
    public async Task A_path_outside_the_root_is_refused_without_reading_it(string path)
    {
        var tools = McpTestSupport.Tools(_root);

        var result = await tools.CallAsync("inspect", $$"""{ "path": "{{path}}" }""");

        await Assert.That(result.IsError).IsTrue();
        await Assert.That(result.Payload()["error"]!["message"]!.GetValue<string>()).Contains("is outside the root");
    }

    [Test]
    public async Task An_absolute_path_outside_the_root_is_refused()
    {
        var tools = McpTestSupport.Tools(_root);
        var secret = Path.Combine(_outside.Path, "secret.dot").Replace("\\", "\\\\", StringComparison.Ordinal);

        var result = await tools.CallAsync("inspect", $$"""{ "path": "{{secret}}" }""");

        await Assert.That(result.Payload()["error"]!["message"]!.GetValue<string>()).Contains("is outside the root");
    }

    [Test]
    public async Task A_path_inside_the_root_is_read()
    {
        var tools = McpTestSupport.Tools(_root);

        var result = await tools.CallAsync("inspect", """{ "path": "graph.dot" }""");

        await Assert.That(result.IsError).IsNotEqualTo(true);
        await Assert.That(result.Payload()["vertexCount"]!.GetValue<int>()).IsEqualTo(2);
    }

    [Test]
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

        await Assert.That(result.Payload()["error"]!["message"]!.GetValue<string>()).Contains("is outside the root");
    }

    [Test]
    [Arguments("second")]
    [Arguments("second/../root/second")]
    public async Task A_link_that_leads_outside_through_another_link_is_refused(string target)
    {
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(_root, "second"), _outside.Path);
            Directory.CreateSymbolicLink(Path.Combine(_root, "first"), Path.Combine(target.Split('/')) + Path.DirectorySeparatorChar + "root" + Path.DirectorySeparatorChar + "..");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return; // As above.
        }

        var result = await McpTestSupport.Tools(_root).CallAsync("inspect", """{ "path": "first/secret.dot" }""");

        await Assert.That(result.Payload()["error"]!["message"]!.GetValue<string>()).Contains("is outside the root");
    }

    [Test]
    public async Task Without_allow_write_there_is_no_view_tool()
    {
        var tools = McpTestSupport.Tools(_root);

        await Assert.That(tools.Tools).DoesNotContain(tool => tool.Name == "view");
        await Assert.ThrowsExactlyAsync<ModelContextProtocol.McpProtocolException>(() => tools.CallAsync("view", """{ "path": "graph.dot", "output": "graph.html" }"""));
        await Assert.That(Directory.GetFiles(_root).Select(path => Path.GetFileName(path))).IsEquivalentTo(["graph.dot"], CollectionOrdering.Matching);
    }

    [Test]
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

        await Assert.That(result.IsError).IsNotEqualTo(true);
        await Assert.That(File.Exists(Path.Combine(_root, "views", "graph.html"))).IsTrue();
        await Assert.That(result.Payload()["outputPath"]!.GetValue<string>()).IsEqualTo(Path.Combine(_root, "views", "graph.html"));
    }

    [Test]
    public async Task View_does_not_overwrite_a_file_unless_forced()
    {
        File.WriteAllText(Path.Combine(_root, "graph.html"), "mine");
        var tools = McpTestSupport.Tools(_root, allowWrite: true);

        var refused = await tools.CallAsync("view", """{ "path": "graph.dot", "output": "graph.html" }""");
        await Assert.That(refused.IsError).IsTrue();
        await Assert.That(File.ReadAllText(Path.Combine(_root, "graph.html"))).IsEqualTo("mine");

        var forced = await tools.CallAsync("view", """{ "path": "graph.dot", "output": "graph.html", "force": true }""");
        await Assert.That(forced.IsError).IsNotEqualTo(true);
        await Assert.That(File.ReadAllText(Path.Combine(_root, "graph.html"))).IsNotEqualTo("mine");
    }

    [Test]
    public async Task View_refuses_an_output_outside_the_root()
    {
        var tools = McpTestSupport.Tools(_root, allowWrite: true);

        var result = await tools.CallAsync("view", """{ "path": "graph.dot", "output": "../page.html" }""");

        await Assert.That(result.IsError).IsTrue();
        await Assert.That(File.Exists(Path.Combine(_outside.Path, "page.html"))).IsFalse();
    }
}
