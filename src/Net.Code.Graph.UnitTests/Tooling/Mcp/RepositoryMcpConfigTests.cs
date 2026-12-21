using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>The repository's <c>.mcp.json</c> runs this repository's <c>graph mcp</c> from source, next to Roslynk.</summary>
public sealed class RepositoryMcpConfigTests
{
    [Test]
    public async Task The_graph_server_runs_an_existing_project_with_a_command_line_that_parses()
    {
        var repository = Directory.GetParent(Site.LlmsTxtTests.FindDocs())!.FullName;
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(repository, ".mcp.json")));
        var graph = config.RootElement.GetProperty("mcpServers").GetProperty("graph");
        string[] args = [.. graph.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!)];

        await Assert.That(graph.GetProperty("type").GetString()).IsEqualTo("stdio");
        await Assert.That(graph.GetProperty("command").GetString()).IsEqualTo("dotnet");
        await Assert.That(args[..2]).IsEquivalentTo(["run", "--project"], CollectionOrdering.Matching);
        await Assert.That(File.Exists(Path.Combine(repository, args[2], "Net.Code.Graph.Tool.csproj"))).IsTrue();
        var toolArguments = args[(Array.IndexOf(args, "--") + 1)..];
        await Assert.That(toolArguments[0]).IsEqualTo("mcp");
        var parsed = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser()).Parse(toolArguments);
        await Assert.That(parsed.Errors).IsEmpty();
        await Assert.That(parsed.CommandResult.Command.Name).IsEqualTo("mcp");
    }

    [Test]
    public async Task Roslynk_stays_next_to_it()
    {
        var repository = Directory.GetParent(Site.LlmsTxtTests.FindDocs())!.FullName;
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(repository, ".mcp.json")));
        var roslynk = config.RootElement.GetProperty("mcpServers").GetProperty("roslynk");

        await Assert.That(roslynk.GetProperty("command").GetString()).IsEqualTo("dnx");
        await Assert.That(roslynk.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!)).IsEquivalentTo(["Roslynk", "--yes", "--", "stdio"], CollectionOrdering.Matching);
    }
}
