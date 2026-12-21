using ModelContextProtocol.Protocol;
using Net.Code.Graph.Tool.Json;
using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>The resources (CLI reference, catalogue, schemas, checking results) and the <c>analyze-graph</c> prompt.</summary>
public sealed class McpResourcesTests : IDisposable
{
    private readonly TempDirectory _root = new();

    public void Dispose() => _root.Dispose();

    [Test]
    public async Task The_resources_are_the_reference_the_catalogue_the_checking_page_and_a_schema_per_command()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        var resources = await mcp.Client.ListResourcesAsync();

        var uris = resources.Select(resource => resource.Uri).ToList();
        await Assert.That(uris).Contains(GraphMcpCatalog.CliReferenceUri);
        await Assert.That(uris).Contains(GraphMcpCatalog.CatalogueUri);
        await Assert.That(uris).Contains(GraphMcpCatalog.CheckingResultsUri);
        await Assert.That(uris).Contains("graph://schemas/run-shortest-path.json");
        await Assert.That(uris).Contains("graph://schemas/verify.json");
        await Assert.That(uris).Contains("graph://schemas/error.json");
    }

    [Test]
    [Arguments(GraphMcpCatalog.CatalogueUri, "questions.json")]
    [Arguments(GraphMcpCatalog.CliReferenceUri, "GRAPH_CLI.md")]
    [Arguments(GraphMcpCatalog.CheckingResultsUri, "CHECKING_RESULTS.md")]
    [Arguments("graph://schemas/run-shortest-path.json", "schemas/v1/run-shortest-path.json")]
    public async Task A_resource_holds_the_content_of_its_file_in_docs(string uri, string file)
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        var result = await mcp.Client.ReadResourceAsync(uri);

        var contents = await Assert.That((await Assert.That(result.Contents).HasSingleItem())).IsTypeOf<TextResourceContents>();
        var expected = File.ReadAllText(Path.Combine(Site.LlmsTxtTests.FindDocs(), file));
        await Assert.That(contents!.Text.ReplaceLineEndings("\n").TrimEnd()).IsEqualTo(expected.ReplaceLineEndings("\n").TrimEnd());
    }

    [Test]
    public async Task An_unknown_resource_is_a_protocol_error()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path));

        await Assert.ThrowsExactlyAsync<ModelContextProtocol.McpProtocolException>(() => mcp.Client.ReadResourceAsync("graph://nothing").AsTask());
    }

    [Test]
    public async Task The_prompt_describes_the_loop_from_question_to_view()
    {
        await using var mcp = await InMemoryMcp.StartAsync(McpTestSupport.Options(_root.Path, allowWrite: true));

        var prompts = await mcp.Client.ListPromptsAsync();
        var prompt = await mcp.Client.GetPromptAsync("analyze-graph", new Dictionary<string, object?> { ["goal"] = "the cheapest route from A to F" });

        await Assert.That(prompts.Select(each => each.Name)).IsEquivalentTo(["analyze-graph"], CollectionOrdering.Matching);
        var text = (await Assert.That((await Assert.That(prompt.Messages).HasSingleItem()).Content).IsTypeOf<TextContentBlock>())!.Text;
        await Assert.That(text).Contains("the cheapest route from A to F");
        foreach (var step in (string[])["'questions'", "'solve'", "'choice.reasons'", "'verification'", "'view'"])
        {
            await Assert.That(text).Contains(step);
        }
    }

    [Test]
    public async Task Without_writing_the_prompt_points_to_the_command_line_view()
    {
        var text = ((TextContentBlock)GraphMcpCatalog.PromptResult(null, "route.dot", canWrite: false).Messages[0].Content).Text;

        await Assert.That(text).Contains("graph view <file> --overlay");
        await Assert.That(text).Contains("'route.dot'");
    }

    [Test]
    public async Task Every_schema_resource_is_a_committed_schema()
    {
        var tools = McpTestSupport.Tools(_root.Path);
        var schemas = new GraphMcpCatalog(tools.CommandTree).Resources().Where(resource => resource.Uri.StartsWith(GraphMcpCatalog.SchemaUriPrefix, StringComparison.Ordinal));

        foreach (var schema in schemas)
        {
            await Assert.That(File.Exists(Path.Combine(Site.LlmsTxtTests.FindDocs(), "schemas", "v1", schema.Uri[GraphMcpCatalog.SchemaUriPrefix.Length..]))).IsTrue();
        }
        await Assert.That(schemas.Count()).IsEqualTo(CliSchemas.Names(tools.CommandTree).Count);
    }
}
