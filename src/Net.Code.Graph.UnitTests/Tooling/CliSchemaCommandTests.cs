using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>graph schema</c>: the JSON schema of a command's payload.</summary>
public sealed class CliSchemaCommandTests
{
    [Test]
    [Arguments("run shortest-path")]
    [Arguments("run", "shortest-path")]
    public async Task Schema_prints_the_schema_of_a_command(params string[] command)
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", .. command], console, new FakeProcessRunner());

        using var schema = JsonDocument.Parse(console.OutputText);
        var properties = schema.RootElement.GetProperty("properties");
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(schema.RootElement.GetProperty("$schema").GetString()).IsEqualTo("https://json-schema.org/draft/2020-12/schema");
        foreach (var name in (string[])["schemaVersion", "command", "algorithm", "source", "target", "reachable"])
        {
            await Assert.That(properties.TryGetProperty(name, out _)).IsTrue();
        }
        await Assert.That(console.OutputText.ReplaceLineEndings("\n")).IsEqualTo(File.ReadAllText(Path.Combine(CliJsonSchemaTests.SchemaFolder, "run-shortest-path.json")).ReplaceLineEndings("\n").TrimEnd());
    }

    [Test]
    public async Task List_names_every_command_with_a_schema()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", "--list"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).Contains("run shortest-path");
        await Assert.That(console.OutputLines).Contains("generate cycle");
        await Assert.That(console.OutputLines).Contains("schema");
        await Assert.That(console.OutputLines).Contains("error");
        await Assert.That(console.OutputLines).IsEquivalentTo(console.OutputLines.Order(StringComparer.Ordinal), CollectionOrdering.Matching);
    }

    [Test]
    public async Task List_as_json_is_a_versioned_payload()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", "--list", "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("command").GetString()).IsEqualTo("schema");
        await Assert.That(document.RootElement.GetProperty("commands").EnumerateArray().Select(name => name.GetString())).Contains("inspect");
    }

    [Test]
    public async Task Schema_as_json_wraps_the_schema_with_its_name()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", "inspect", "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("name").GetString()).IsEqualTo("inspect");
        await Assert.That(document.RootElement.GetProperty("schema").GetProperty("properties").TryGetProperty("vertexCount", out _)).IsTrue();
    }

    [Test]
    public async Task Unknown_command_is_a_usage_error_that_hints_at_the_list()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", "run", "frobnicate", "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        var error = document.RootElement.GetProperty("error");
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("usage-error");
        await Assert.That(error.GetProperty("message").GetString()).Contains("'run frobnicate'");
        await Assert.That(error.GetProperty("hint").GetString()).Contains("graph schema --list");
    }
}
