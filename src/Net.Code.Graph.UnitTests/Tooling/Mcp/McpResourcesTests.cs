using ModelContextProtocol.Protocol;
using Net.Code.Graph.Tool.Json;
using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>The resources (CLI reference, catalogue, schemas, checking results) and the <c>analyze-graph</c> prompt.</summary>
public sealed class McpResourcesTests : IDisposable
{
    private readonly TempDirectory _root = new();

    public void Dispose() => _root.Dispose();

    [Fact]
    public async Task The_resources_are_the_reference_the_catalogue_the_checking_page_and_a_schema_per_command()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        var resources = await mcp.Client.ListResourcesAsync();

        var uris = resources.Select(resource => resource.Uri).ToList();
        Assert.Contains(GraphMcpCatalog.CliReferenceUri, uris);
        Assert.Contains(GraphMcpCatalog.CatalogueUri, uris);
        Assert.Contains(GraphMcpCatalog.CheckingResultsUri, uris);
        Assert.Contains("graph://schemas/run-shortest-path.json", uris);
        Assert.Contains("graph://schemas/verify.json", uris);
        Assert.Contains("graph://schemas/error.json", uris);
    }

    [Theory]
    [InlineData(GraphMcpCatalog.CatalogueUri, "questions.json")]
    [InlineData(GraphMcpCatalog.CliReferenceUri, "GRAPH_CLI.md")]
    [InlineData(GraphMcpCatalog.CheckingResultsUri, "CHECKING_RESULTS.md")]
    [InlineData("graph://schemas/run-shortest-path.json", "schemas/v1/run-shortest-path.json")]
    public async Task A_resource_holds_the_content_of_its_file_in_docs(string uri, string file)
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        var result = await mcp.Client.ReadResourceAsync(uri);

        var contents = Assert.IsType<TextResourceContents>(Assert.Single(result.Contents));
        var expected = File.ReadAllText(Path.Combine(Site.LlmsTxtTests.FindDocs(), file));
        Assert.Equal(expected.ReplaceLineEndings("\n").TrimEnd(), contents.Text.ReplaceLineEndings("\n").TrimEnd());
    }

    [Fact]
    public async Task An_unknown_resource_is_a_protocol_error()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        await Assert.ThrowsAsync<ModelContextProtocol.McpProtocolException>(() => mcp.Client.ReadResourceAsync("graph://nothing").AsTask());
    }

    [Fact]
    public async Task The_prompt_describes_the_loop_from_question_to_view()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path, allowWrite: true));

        var prompts = await mcp.Client.ListPromptsAsync();
        var prompt = await mcp.Client.GetPromptAsync("analyze-graph", new Dictionary<string, object?> { ["goal"] = "the cheapest route from A to F" });

        Assert.Equal(["analyze-graph"], prompts.Select(each => each.Name));
        var text = Assert.IsType<TextContentBlock>(Assert.Single(prompt.Messages).Content).Text;
        Assert.Contains("the cheapest route from A to F", text, StringComparison.Ordinal);
        foreach (var step in (string[])["'questions'", "'solve'", "'choice.reasons'", "'verification'", "'view'"])
        {
            Assert.Contains(step, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Without_writing_the_prompt_points_to_the_command_line_view()
    {
        var text = ((TextContentBlock)GraphMcpCatalog.PromptResult(null, "route.dot", canWrite: false).Messages[0].Content).Text;

        Assert.Contains("graph view <file> --overlay", text, StringComparison.Ordinal);
        Assert.Contains("'route.dot'", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_schema_resource_is_a_committed_schema()
    {
        var tools = McpTestSupport.Tools(_root.Path);
        var schemas = new GraphMcpCatalog(tools.CommandTree).Resources().Where(resource => resource.Uri.StartsWith(GraphMcpCatalog.SchemaUriPrefix, StringComparison.Ordinal));

        Assert.All(schemas, schema => Assert.True(
            File.Exists(Path.Combine(Site.LlmsTxtTests.FindDocs(), "schemas", "v1", schema.Uri[GraphMcpCatalog.SchemaUriPrefix.Length..])),
            schema.Uri));
        Assert.Equal(CliSchemas.Names(tools.CommandTree).Count, schemas.Count());
    }
}
