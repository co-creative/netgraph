using System.Text.Json;
using System.Text.Json.Nodes;
using Net.Code.Graph.Site;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// The JSON schemas committed under <c>docs/schemas/v1</c>: generated from the payload types, and matched by what the
/// commands write. After a deliberate payload change, review the new schemas and regenerate them with
/// <c>UPDATE_CLI_JSON_SCHEMAS=1</c>.
/// </summary>
public sealed class CliJsonSchemaTests
{
    internal static string SchemaFolder { get; } = Path.Combine(Site.LlmsTxtTests.FindDocs(), "schemas", "v1");

    [Fact]
    public void Committed_schemas_equal_the_generated_ones()
    {
        var generated = CliSchemas.Names(Root()).ToDictionary(
            name => CliSchemas.FileName(name),
            name => CliSchemas.ToText(CliSchemas.Generate(name)) + "\n",
            StringComparer.Ordinal);

        if (Environment.GetEnvironmentVariable("UPDATE_CLI_JSON_SCHEMAS") == "1")
        {
            Directory.CreateDirectory(SchemaFolder);
            foreach (var stale in Directory.GetFiles(SchemaFolder, "*.json").Where(path => !generated.ContainsKey(Path.GetFileName(path))))
            {
                File.Delete(stale);
            }

            foreach (var (file, schema) in generated)
            {
                File.WriteAllText(Path.Combine(SchemaFolder, file), schema);
            }
        }

        Assert.Equal(
            generated.Keys.Order(StringComparer.Ordinal),
            Directory.GetFiles(SchemaFolder, "*.json").Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.All(generated, pair => Assert.Equal(pair.Value, File.ReadAllText(Path.Combine(SchemaFolder, pair.Key)).ReplaceLineEndings("\n")));
    }

    [Fact]
    public void The_built_site_publishes_every_schema()
    {
        using var site = new Site.TemporarySite();

        var result = SiteBuilder.Build(Site.LlmsTxtTests.FindDocs(), site.Output);

        Assert.Empty(result.Errors);
        Assert.All(
            Directory.GetFiles(SchemaFolder, "*.json"),
            file => Assert.Equal(File.ReadAllText(file).ReplaceLineEndings("\n"), site.Read(Path.Combine("schemas", "v1", Path.GetFileName(file)))));
    }

    [Fact]
    public void Every_command_has_a_schema()
    {
        var root = Root();

        // 'graph mcp' writes protocol messages, not a payload.
        Assert.Equal(
            LeafPaths(root, prefix: null).Where(path => path != "mcp").Append("error").Order(StringComparer.Ordinal),
            CliSchemas.Names(root).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Schemas_use_draft_2020_12_and_allow_added_fields()
    {
        var schema = CliSchemas.Generate("run shortest-path");

        Assert.Equal("https://json-schema.org/draft/2020-12/schema", schema["$schema"]!.GetValue<string>());
        Assert.Equal("https://jhgbrt.github.io/graph/schemas/v1/run-shortest-path.json", schema["$id"]!.GetValue<string>());
        Assert.Null(schema["additionalProperties"]);
        Assert.Equal(["schemaVersion", "command"], schema["required"]!.AsArray().Take(2).Select(node => node!.GetValue<string>()));
        Assert.Equal(1, schema["properties"]!["schemaVersion"]!["const"]!.GetValue<int>());
    }

    [Theory]
    [MemberData(nameof(CliJsonSnapshotTests.Cases), MemberType = typeof(CliJsonSnapshotTests))]
    public async Task Every_payload_validates_against_its_schema(string name, string commandLine)
    {
        using var temp = new TempDirectory();
        var console = new RecordingConsole();

        await GraphCli.RunAsync([.. CliJsonSnapshotTests.Arguments(commandLine, temp), "--json"], console, new FakeProcessRunner());

        AssertValid(CliJsonContractTests.CommandPath(commandLine), console.OutputText, name);
    }

    [Theory]
    [InlineData("generate cycle --vertices 4")]
    [InlineData("generate grid --rows 2 --columns 3")]
    [InlineData("convert --input route-map.dot --to gml --output OUT")]
    [InlineData("render --input route-map.dot --output OUT")]
    [InlineData("view --input route-map.dot --output OUT --no-open")]
    [InlineData("schema run shortest-path")]
    [InlineData("schema --list")]
    [InlineData("questions")]
    [InlineData("questions shortest-path")]
    [InlineData("solve shortest-path --input route-map.dot --source A --target F")]
    [InlineData("solve order --input dependency-dag.dot --explain-only")]
    public async Task Payloads_of_the_other_commands_validate(string commandLine)
    {
        using var temp = new TempDirectory();
        var console = new RecordingConsole();
        string[] args = [.. CliJsonSnapshotTests.Arguments(commandLine, temp).Select(word => word == "OUT" ? temp.GetPath("out.txt") : word), "--json"];

        var exitCode = await GraphCli.RunAsync(args, console, new FakeProcessRunner(), browser: new RecordingBrowser());

        Assert.Equal(0, exitCode);
        var command = string.Join(' ', commandLine.Split(' ').Take(commandLine.StartsWith("generate", StringComparison.Ordinal) ? 2 : 1));
        AssertValid(command, console.OutputText, commandLine);
    }

    [Fact]
    public async Task Error_payloads_validate()
    {
        var console = new RecordingConsole();

        await GraphCli.RunAsync(["inspect", "--input", "missing.dot", "--json"], console, new FakeProcessRunner());

        AssertValid("error", console.OutputText, "missing input");
    }

    [Fact]
    public void Validator_rejects_a_payload_that_breaks_its_schema()
    {
        var schema = CliSchemas.Generate("run topological-sort");

        Assert.NotEmpty(JsonSchemaValidator.Validate(schema, JsonNode.Parse("""{"schemaVersion":1,"command":"x","hasCycle":"no","order":[],"cycleVertices":[]}""")));
        Assert.NotEmpty(JsonSchemaValidator.Validate(schema, JsonNode.Parse("""{"schemaVersion":1,"command":"x","order":[]}""")));
        Assert.Empty(JsonSchemaValidator.Validate(schema, JsonNode.Parse("""{"schemaVersion":1,"command":"x","hasCycle":false,"order":["a"],"cycleVertices":[],"later":1}""")));
    }

    private static void AssertValid(string schemaName, string payload, string label)
    {
        var schema = JsonNode.Parse(File.ReadAllText(Path.Combine(SchemaFolder, CliSchemas.FileName(schemaName))))!.AsObject();
        var problems = JsonSchemaValidator.Validate(schema, JsonNode.Parse(payload));

        Assert.True(problems.Count == 0, $"{label}: {string.Join("; ", problems)}");
    }

    private static System.CommandLine.RootCommand Root() =>
        GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());

    private static IEnumerable<string> LeafPaths(System.CommandLine.Command command, string? prefix) =>
        command.Subcommands.Count == 0
            ? [prefix!]
            : command.Subcommands.SelectMany(subcommand => LeafPaths(subcommand, prefix is null ? subcommand.Name : $"{prefix} {subcommand.Name}"));
}
