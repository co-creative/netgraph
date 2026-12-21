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

    [Test]
    public async Task Committed_schemas_equal_the_generated_ones()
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

        await Assert.That(Directory.GetFiles(SchemaFolder, "*.json").Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)).IsEquivalentTo(generated.Keys.Order(StringComparer.Ordinal), CollectionOrdering.Matching);
        foreach (var pair in generated)
        {
            await Assert.That(File.ReadAllText(Path.Combine(SchemaFolder, pair.Key)).ReplaceLineEndings("\n")).IsEqualTo(pair.Value);
        }
    }

    [Test]
    public async Task The_built_site_publishes_every_schema()
    {
        using var site = new Site.TemporarySite();

        var result = SiteBuilder.Build(Site.LlmsTxtTests.FindDocs(), site.Output);

        await Assert.That(result.Errors).IsEmpty();
        foreach (var file in Directory.GetFiles(SchemaFolder, "*.json"))
        {
            await Assert.That(site.Read(Path.Combine("schemas", "v1", Path.GetFileName(file)))).IsEqualTo(File.ReadAllText(file).ReplaceLineEndings("\n"));
        }
    }

    [Test]
    public async Task Every_command_has_a_schema()
    {
        var root = Root();

        // 'graph mcp' writes protocol messages, not a payload.
        await Assert.That(CliSchemas.Names(root).Order(StringComparer.Ordinal)).IsEquivalentTo(LeafPaths(root, prefix: null).Where(path => path != "mcp").Append("error").Order(StringComparer.Ordinal), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Schemas_use_draft_2020_12_and_allow_added_fields()
    {
        var schema = CliSchemas.Generate("run shortest-path");

        await Assert.That(schema["$schema"]!.GetValue<string>()).IsEqualTo("https://json-schema.org/draft/2020-12/schema");
        await Assert.That(schema["$id"]!.GetValue<string>()).IsEqualTo("https://jhgbrt.github.io/graph/schemas/v1/run-shortest-path.json");
        await Assert.That(schema["additionalProperties"]).IsNull();
        await Assert.That(schema["required"]!.AsArray().Take(2).Select(node => node!.GetValue<string>())).IsEquivalentTo(["schemaVersion", "command"], CollectionOrdering.Matching);
        await Assert.That(schema["properties"]!["schemaVersion"]!["const"]!.GetValue<int>()).IsEqualTo(1);
    }

    [Test]
    [MethodDataSource(typeof(CliJsonSnapshotTests), nameof(CliJsonSnapshotTests.Cases))]
    public async Task Every_payload_validates_against_its_schema(string name, string commandLine)
    {
        using var temp = new TempDirectory();
        var console = new RecordingConsole();

        await GraphCli.RunAsync([.. CliJsonSnapshotTests.Arguments(commandLine, temp), "--json"], console, new FakeProcessRunner());

        await AssertValid(CliJsonContractTests.CommandPath(commandLine), console.OutputText, name);
    }

    [Test]
    [Arguments("generate cycle --vertices 4")]
    [Arguments("generate grid --rows 2 --columns 3")]
    [Arguments("convert --input route-map.dot --to gml --output OUT")]
    [Arguments("render --input route-map.dot --output OUT")]
    [Arguments("view --input route-map.dot --output OUT --no-open")]
    [Arguments("schema run shortest-path")]
    [Arguments("schema --list")]
    [Arguments("questions")]
    [Arguments("questions shortest-path")]
    [Arguments("solve shortest-path --input route-map.dot --source A --target F")]
    [Arguments("solve order --input dependency-dag.dot --explain-only")]
    public async Task Payloads_of_the_other_commands_validate(string commandLine)
    {
        using var temp = new TempDirectory();
        var console = new RecordingConsole();
        string[] args = [.. CliJsonSnapshotTests.Arguments(commandLine, temp).Select(word => word == "OUT" ? temp.GetPath("out.txt") : word), "--json"];

        var exitCode = await GraphCli.RunAsync(args, console, new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsEqualTo(0);
        var command = string.Join(' ', commandLine.Split(' ').Take(commandLine.StartsWith("generate", StringComparison.Ordinal) ? 2 : 1));
        await AssertValid(command, console.OutputText, commandLine);
    }

    [Test]
    public async Task Error_payloads_validate()
    {
        var console = new RecordingConsole();

        await GraphCli.RunAsync(["inspect", "--input", "missing.dot", "--json"], console, new FakeProcessRunner());

        await AssertValid("error", console.OutputText, "missing input");
    }

    [Test]
    public async Task Validator_rejects_a_payload_that_breaks_its_schema()
    {
        var schema = CliSchemas.Generate("run topological-sort");

        await Assert.That(JsonSchemaValidator.Validate(schema, JsonNode.Parse("""{"schemaVersion":1,"command":"x","hasCycle":"no","order":[],"cycleVertices":[]}"""))).IsNotEmpty();
        await Assert.That(JsonSchemaValidator.Validate(schema, JsonNode.Parse("""{"schemaVersion":1,"command":"x","order":[]}"""))).IsNotEmpty();
        await Assert.That(JsonSchemaValidator.Validate(schema, JsonNode.Parse("""{"schemaVersion":1,"command":"x","hasCycle":false,"order":["a"],"cycleVertices":[],"later":1}"""))).IsEmpty();
    }

    private static async Task AssertValid(string schemaName, string payload, string label)
    {
        var schema = JsonNode.Parse(File.ReadAllText(Path.Combine(SchemaFolder, CliSchemas.FileName(schemaName))))!.AsObject();
        var problems = JsonSchemaValidator.Validate(schema, JsonNode.Parse(payload));

        await Assert.That(problems.Count == 0).IsTrue().Because($"{label}: {string.Join("; ", problems)}");
    }

    private static System.CommandLine.RootCommand Root() =>
        GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());

    private static IEnumerable<string> LeafPaths(System.CommandLine.Command command, string? prefix) =>
        command.Subcommands.Count == 0
            ? [prefix!]
            : command.Subcommands.SelectMany(subcommand => LeafPaths(subcommand, prefix is null ? subcommand.Name : $"{prefix} {subcommand.Name}"));
}
