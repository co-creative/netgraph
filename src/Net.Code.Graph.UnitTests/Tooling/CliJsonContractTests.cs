using System.Text.Json;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>The versioned JSON payload contract of the <c>graph</c> tool.</summary>
public sealed class CliJsonContractTests
{
    [Test]
    [MethodDataSource(typeof(CliJsonSnapshotTests), nameof(CliJsonSnapshotTests.Cases))]
    public async Task EveryPayloadIsVersioned(string name, string commandLine)
    {
        using var temp = new TempDirectory();
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            [.. CliJsonSnapshotTests.Arguments(commandLine, temp), "--json"],
            console,
            new FakeProcessRunner(),
            browser: new RecordingBrowser());

        await Assert.That(exitCode == 0).IsTrue();
        using var document = JsonDocument.Parse(console.OutputText);
        var properties = document.RootElement.EnumerateObject().Select(property => property.Name).ToArray();
        await Assert.That(properties[..2]).IsEquivalentTo(["schemaVersion", "command"], CollectionOrdering.Matching);
        await Assert.That(document.RootElement.GetProperty("schemaVersion").GetInt32()).IsEqualTo(1);
        await Assert.That(document.RootElement.GetProperty("command").GetString()).IsEqualTo(CommandPath(commandLine));
    }

    [Test]
    public async Task EdgeReferences()
    {
        var graph = GraphReader.Read("digraph { a -> b; c -> a; a -> b; b -> c -> d; }", GraphFormat.Dot);
        var references = EdgeReferenceMap.For(graph);

        var edges = graph.Edges;
        await Assert.That(edges.Select(edge => references[edge].Index)).IsEquivalentTo([0, 1, 2, 3, 4], CollectionOrdering.Matching);
        await Assert.That(references[edges[0]]).IsEqualTo(new EdgeReference("a", "b", 0));
        await Assert.That(references[edges[1]]).IsEqualTo(new EdgeReference("c", "a", 1));
        await Assert.That(references[edges[2]]).IsEqualTo(new EdgeReference("a", "b", 2));
        await Assert.That(references[edges[3]]).IsEqualTo(new EdgeReference("b", "c", 3));
        await Assert.That(references[edges[4]]).IsEqualTo(new EdgeReference("c", "d", 4));
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(references[edges[2]], GraphCliJsonContext.Default.EdgeReference));
        await Assert.That(JsonSerializer.Serialize(json.RootElement)).IsEqualTo("""{"source":"a","target":"b","index":2}""");
    }

    [Test]
    public async Task OutputIsDeterministic()
    {
        using var temp = new TempDirectory();
        string[] isomorphism = [.. CliJsonSnapshotTests.Arguments("run isomorphism first-path.dot second-path.dot", temp), "--json"];
        string[] pageRank = [.. CliJsonSnapshotTests.Arguments("run pagerank --input social-network.dot", temp), "--json"];

        var first = await Output(pageRank);
        var second = await Output(pageRank);
        var mapping = await Output(isomorphism);

        await Assert.That(second).IsEqualTo(first);
        using var document = JsonDocument.Parse(mapping);
        var keys = document.RootElement.GetProperty("mapping").EnumerateObject().Select(property => property.Name).ToArray();
        await Assert.That(keys).IsEquivalentTo(keys.Order(StringComparer.Ordinal), CollectionOrdering.Matching);
        await Assert.That(keys).IsEquivalentTo(["Amy", "Bob", "Zed"], CollectionOrdering.Matching);
    }

    /// <summary>The command words of a command line: everything before the first option or file argument.</summary>
    internal static string CommandPath(string commandLine) =>
        string.Join(' ', commandLine.Split(' ').TakeWhile(word => !word.StartsWith('-') && !word.Contains('.', StringComparison.Ordinal)));

    private static async Task<string> Output(string[] args)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(args, console, new FakeProcessRunner());
        await Assert.That(exitCode).IsEqualTo(0);
        return console.OutputText;
    }
}
