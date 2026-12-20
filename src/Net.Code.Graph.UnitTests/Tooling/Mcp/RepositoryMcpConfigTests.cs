using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>The repository's <c>.mcp.json</c> runs this repository's <c>graph mcp</c> from source, next to Roslynk.</summary>
public sealed class RepositoryMcpConfigTests
{
    [Fact]
    public void The_graph_server_runs_an_existing_project_with_a_command_line_that_parses()
    {
        var repository = Directory.GetParent(Site.LlmsTxtTests.FindDocs())!.FullName;
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(repository, ".mcp.json")));
        var graph = config.RootElement.GetProperty("mcpServers").GetProperty("graph");
        string[] args = [.. graph.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!)];

        Assert.Equal("stdio", graph.GetProperty("type").GetString());
        Assert.Equal("dotnet", graph.GetProperty("command").GetString());
        Assert.Equal(["run", "--project"], args[..2]);
        Assert.True(File.Exists(Path.Combine(repository, args[2], "Net.Code.Graph.Tool.csproj")), args[2]);
        var toolArguments = args[(Array.IndexOf(args, "--") + 1)..];
        Assert.Equal("mcp", toolArguments[0]);
        var parsed = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser()).Parse(toolArguments);
        Assert.Empty(parsed.Errors);
        Assert.Equal("mcp", parsed.CommandResult.Command.Name);
    }

    [Fact]
    public void Roslynk_stays_next_to_it()
    {
        var repository = Directory.GetParent(Site.LlmsTxtTests.FindDocs())!.FullName;
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(repository, ".mcp.json")));
        var roslynk = config.RootElement.GetProperty("mcpServers").GetProperty("roslynk");

        Assert.Equal("dnx", roslynk.GetProperty("command").GetString());
        Assert.Equal(["Roslynk", "--yes", "--", "stdio"], roslynk.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()));
    }
}
