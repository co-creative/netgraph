using System.Text.Json;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>The versioned JSON payload contract of the <c>graph</c> tool.</summary>
public sealed class CliJsonContractTests
{
    [Theory]
    [MemberData(nameof(CliJsonSnapshotTests.Cases), MemberType = typeof(CliJsonSnapshotTests))]
    public async Task EveryPayloadIsVersioned(string name, string commandLine)
    {
        using var temp = new TempDirectory();
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            [.. CliJsonSnapshotTests.Arguments(commandLine, temp), "--json"],
            console,
            new FakeProcessRunner(),
            browser: new RecordingBrowser());

        Assert.True(exitCode == 0, name);
        using var document = JsonDocument.Parse(console.OutputText);
        var properties = document.RootElement.EnumerateObject().Select(property => property.Name).ToArray();
        Assert.Equal(["schemaVersion", "command"], properties[..2]);
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(CommandPath(commandLine), document.RootElement.GetProperty("command").GetString());
    }

    [Fact]
    public void EdgeReferences()
    {
        var graph = GraphReader.Read("digraph { a -> b; c -> a; a -> b; b -> c -> d; }", GraphFormat.Dot);
        var references = EdgeReferenceMap.For(graph);

        var edges = graph.Edges;
        Assert.Equal([0, 1, 2, 3, 4], edges.Select(edge => references[edge].Index));
        Assert.Equal(new EdgeReference("a", "b", 0), references[edges[0]]);
        Assert.Equal(new EdgeReference("c", "a", 1), references[edges[1]]);
        Assert.Equal(new EdgeReference("a", "b", 2), references[edges[2]]);
        Assert.Equal(new EdgeReference("b", "c", 3), references[edges[3]]);
        Assert.Equal(new EdgeReference("c", "d", 4), references[edges[4]]);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(references[edges[2]], GraphCliJsonContext.Default.EdgeReference));
        Assert.Equal("""{"source":"a","target":"b","index":2}""", JsonSerializer.Serialize(json.RootElement));
    }

    [Fact]
    public async Task OutputIsDeterministic()
    {
        using var temp = new TempDirectory();
        string[] isomorphism = [.. CliJsonSnapshotTests.Arguments("run isomorphism first-path.dot second-path.dot", temp), "--json"];
        string[] pageRank = [.. CliJsonSnapshotTests.Arguments("run pagerank --input social-network.dot", temp), "--json"];

        var first = await Output(pageRank);
        var second = await Output(pageRank);
        var mapping = await Output(isomorphism);

        Assert.Equal(first, second);
        using var document = JsonDocument.Parse(mapping);
        var keys = document.RootElement.GetProperty("mapping").EnumerateObject().Select(property => property.Name).ToArray();
        Assert.Equal(keys.Order(StringComparer.Ordinal), keys);
        Assert.Equal(["Amy", "Bob", "Zed"], keys);
    }

    /// <summary>The command words of a command line: everything before the first option or file argument.</summary>
    internal static string CommandPath(string commandLine) =>
        string.Join(' ', commandLine.Split(' ').TakeWhile(word => !word.StartsWith('-') && !word.Contains('.', StringComparison.Ordinal)));

    private static async Task<string> Output(string[] args)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(args, console, new FakeProcessRunner());
        Assert.Equal(0, exitCode);
        return console.OutputText;
    }
}
