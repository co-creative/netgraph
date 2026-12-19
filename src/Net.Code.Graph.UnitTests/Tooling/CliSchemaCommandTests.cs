using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>graph schema</c>: the JSON schema of a command's payload.</summary>
public sealed class CliSchemaCommandTests
{
    [Theory]
    [InlineData("run shortest-path")]
    [InlineData("run", "shortest-path")]
    public async Task Schema_prints_the_schema_of_a_command(params string[] command)
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", .. command], console, new FakeProcessRunner());

        using var schema = JsonDocument.Parse(console.OutputText);
        var properties = schema.RootElement.GetProperty("properties");
        Assert.Equal(0, exitCode);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", schema.RootElement.GetProperty("$schema").GetString());
        Assert.All(
            ["schemaVersion", "command", "algorithm", "source", "target", "reachable"],
            name => Assert.True(properties.TryGetProperty(name, out _), name));
        Assert.Equal(
            File.ReadAllText(Path.Combine(CliJsonSchemaTests.SchemaFolder, "run-shortest-path.json")).ReplaceLineEndings("\n").TrimEnd(),
            console.OutputText.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task List_names_every_command_with_a_schema()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", "--list"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("run shortest-path", console.OutputLines);
        Assert.Contains("generate cycle", console.OutputLines);
        Assert.Contains("schema", console.OutputLines);
        Assert.Contains("error", console.OutputLines);
        Assert.Equal(console.OutputLines.Order(StringComparer.Ordinal), console.OutputLines);
    }

    [Fact]
    public async Task List_as_json_is_a_versioned_payload()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", "--list", "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal("schema", document.RootElement.GetProperty("command").GetString());
        Assert.Contains("inspect", document.RootElement.GetProperty("commands").EnumerateArray().Select(name => name.GetString()));
    }

    [Fact]
    public async Task Schema_as_json_wraps_the_schema_with_its_name()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", "inspect", "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal("inspect", document.RootElement.GetProperty("name").GetString());
        Assert.True(document.RootElement.GetProperty("schema").GetProperty("properties").TryGetProperty("vertexCount", out _));
    }

    [Fact]
    public async Task Unknown_command_is_a_usage_error_that_hints_at_the_list()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["schema", "run", "frobnicate", "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        var error = document.RootElement.GetProperty("error");
        Assert.Equal(1, exitCode);
        Assert.Equal("usage-error", error.GetProperty("code").GetString());
        Assert.Contains("'run frobnicate'", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Contains("graph schema --list", error.GetProperty("hint").GetString(), StringComparison.Ordinal);
    }
}
