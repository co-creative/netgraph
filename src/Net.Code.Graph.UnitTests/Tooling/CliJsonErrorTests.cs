using System.CommandLine;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>Failures with <c>--json</c>: an error payload on standard output, the plain message on standard error.</summary>
public sealed partial class CliJsonErrorTests
{
    private const string Graph = """
        digraph G {
          A -> B [weight=1];
          B -> C [weight=-2];
        }
        """;

    [Test]
    public async Task Usage_error_has_code_exit_code_and_message()
    {
        var (exitCode, error, console) = await RunAsync("run pagerank --input g.dot --damping 2");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("usage-error");
        await Assert.That(error.GetProperty("exitCode").GetInt32()).IsEqualTo(1);
        await Assert.That(error.GetProperty("message").GetString()).IsEqualTo("damping must be between 0 and 1.");
        await Assert.That(error.GetProperty("hint").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(error.TryGetProperty("location", out _)).IsFalse();
        await Assert.That(console.ErrorText).IsEqualTo("damping must be between 0 and 1.");
    }

    [Test]
    public async Task Unknown_vertex_is_an_algorithm_error_with_a_hint()
    {
        var (exitCode, error, console) = await RunAsync("run shortest-path --input g.dot --source A --target Z");

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("algorithm-error");
        await Assert.That(error.GetProperty("exitCode").GetInt32()).IsEqualTo(4);
        await Assert.That(error.GetProperty("message").GetString()).Contains("'Z'");
        await Assert.That(error.GetProperty("hint").GetString()).Contains("graph run components --input ");
        await Assert.That(console.ErrorText).IsEqualTo("Target vertex 'Z' was not found.");
    }

    [Test]
    public async Task Negative_weight_with_dijkstra_hints_at_bellman_ford()
    {
        var (exitCode, error, _) = await RunAsync("run shortest-path --input g.dot --source A --target C");

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("algorithm-error");
        await Assert.That(error.GetProperty("hint").GetString()).Contains("--algorithm bellman-ford");
    }

    [Test]
    public async Task Cycle_in_a_transitive_reduction_hints_at_topological_sort()
    {
        var (exitCode, error, _) = await RunAsync("run transitive-reduction --input cycle.dot");

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(error.GetProperty("hint").GetString()).Contains("graph run topological-sort --input ");
    }

    [Test]
    public async Task Parse_error_in_dot_names_the_line()
    {
        var (exitCode, error, console) = await RunAsync("inspect --input broken.dot");

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("graph-parse-error");
        await Assert.That(error.GetProperty("exitCode").GetInt32()).IsEqualTo(3);
        await Assert.That(error.GetProperty("location").GetProperty("line").GetInt32()).IsEqualTo(4);
        await Assert.That(error.GetProperty("location").GetProperty("column").GetInt32()).IsEqualTo(8);
        await Assert.That(console.ErrorText).IsEqualTo(error.GetProperty("message").GetString());
    }

    [Test]
    public async Task Parse_error_in_graphml_names_the_line_and_column()
    {
        var (exitCode, error, _) = await RunAsync("inspect --input broken.graphml");

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("graph-parse-error");
        // The XML reader notices the unclosed <node> at the end tag on line 4.
        await Assert.That(error.GetProperty("location").GetProperty("line").GetInt32()).IsEqualTo(4);
        await Assert.That(error.GetProperty("location").GetProperty("column").GetInt32() > 0).IsTrue();
    }

    [Test]
    public async Task Parse_error_in_an_edge_list_names_the_line_only()
    {
        var (exitCode, error, _) = await RunAsync("inspect --input broken.csv");

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(error.GetProperty("location").GetProperty("line").GetInt32()).IsEqualTo(3);
        await Assert.That(error.GetProperty("location").TryGetProperty("column", out _)).IsFalse();
    }

    [Test]
    public async Task Parse_error_without_a_known_place_has_no_location()
    {
        var (exitCode, error, _) = await RunAsync("inspect --input unclosed.dot");

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(error.TryGetProperty("location", out _)).IsFalse();
    }

    [Test]
    public async Task Unreadable_input_is_an_io_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var console = new RecordingConsole();
        int exitCode;
        using (new FileStream(input, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            exitCode = await GraphCli.RunAsync(["inspect", "--input", input, "--json"], console, new FakeProcessRunner());
        }

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(2);
        await Assert.That(document.RootElement.GetProperty("error").GetProperty("code").GetString()).IsEqualTo("io-error");
        await Assert.That(document.RootElement.GetProperty("error").GetProperty("exitCode").GetInt32()).IsEqualTo(2);
    }

    [Test]
    public async Task Error_payload_is_versioned_and_names_the_command()
    {
        using var temp = new TempDirectory();
        var console = new RecordingConsole();

        await GraphCli.RunAsync(["run", "topological-sort", "--input", temp.GetPath("missing.dot"), "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.EnumerateObject().Select(property => property.Name)).IsEquivalentTo(["schemaVersion", "command", "error"], CollectionOrdering.Matching);
        await Assert.That(document.RootElement.GetProperty("schemaVersion").GetInt32()).IsEqualTo(1);
        await Assert.That(document.RootElement.GetProperty("command").GetString()).IsEqualTo("run topological-sort");
    }

    [Test]
    [Arguments(1, "run shortest-path --input g.dot --source A")]
    [Arguments(1, "run pagerank --input g.dot --max-iterations many")]
    [Arguments(129, "run pagerank --input g.dot --colour")]
    public async Task Command_line_error_with_json_writes_an_error_payload(int expected, string commandLine)
    {
        var (exitCode, error, console) = await RunAsync(commandLine);

        await Assert.That(exitCode).IsEqualTo(expected);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("usage-error");
        await Assert.That(error.GetProperty("exitCode").GetInt32()).IsEqualTo(expected);
        await Assert.That(error.GetProperty("hint").GetString()).Contains("graph run ");
        await Assert.That(console.ErrorLines).IsNotEmpty();
    }

    [Test]
    public async Task Without_json_a_failure_writes_nothing_to_standard_output()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "shortest-path", "--input", input, "--source", "A", "--target", "Z"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(console.OutputLines).IsEmpty();
        await Assert.That(console.ErrorText).IsEqualTo("Target vertex 'Z' was not found.");
    }

    [Test]
    public async Task HintsNameRealCommands()
    {
        var root = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());
        var hints = typeof(GraphCli).GetNestedType("CliHints", BindingFlags.NonPublic)!
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Select(method => (string)method.Invoke(null, [.. method.GetParameters().Select(parameter => (object)SampleArgument(parameter.Name!))])!)
            .Concat(typeof(GraphCli).GetNestedType("CliHints", BindingFlags.NonPublic)!
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Select(property => (string)property.GetValue(null)!))
            .ToArray();

        await Assert.That(hints).IsNotEmpty();
        foreach (var hint in hints)
        {
            var commands = QuotedCommand().Matches(hint).Select(match => match.Groups[1].Value).ToArray();
            await Assert.That(commands.Length > 0 || hint.Contains("'--", StringComparison.Ordinal)).IsTrue().Because($"The hint names no command or option: {hint}");
            foreach (var command in commands)
            {
                var parse = root.Parse(command);
                await Assert.That(parse.UnmatchedTokens.Count == 0).IsTrue().Because($"'{command}' in the hint '{hint}' is not a command of the tool.");
                foreach (var option in command.Split(' ').Where(word => word.StartsWith("--", StringComparison.Ordinal) && word != "--help"))
                {
                    await Assert.That(parse.CommandResult.Command.Options).Contains(known => known.Name == option);
                }
            }
        }
    }

    private static string SampleArgument(string parameter) => parameter switch
    {
        "input" => "g.dot",
        "command" => "run shortest-path",
        "oddCycle" => "a -> b -> c -> a",
        "question" => "shortest-path",
        _ => throw new ArgumentOutOfRangeException(nameof(parameter), parameter, "Add a sample value for this hint parameter."),
    };

    [GeneratedRegex("'graph ([^']*)'")]
    private static partial Regex QuotedCommand();

    private static async Task<(int ExitCode, JsonElement Error, RecordingConsole Console)> RunAsync(string commandLine)
    {
        using var temp = new TempDirectory();
        var files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["g.dot"] = temp.WriteFile("g.dot", Graph),
            ["cycle.dot"] = temp.WriteFile("cycle.dot", "digraph { a -> b; b -> a; }"),
            ["broken.dot"] = temp.WriteFile("broken.dot", "// A comment that spans\n// two lines.\ndigraph G {\n  a -> ;\n}\n"),
            ["unclosed.dot"] = temp.WriteFile("unclosed.dot", "digraph G {\n  a -> b;\n"),
            ["broken.csv"] = temp.WriteFile("broken.csv", "source,target\na,b\na,b,extra\n"),
            ["broken.graphml"] = temp.WriteFile("broken.graphml", "<graphml>\n  <graph>\n    <node id=\"a\">\n  </graph>\n</graphml>\n"),
        };
        string[] args = [.. commandLine.Split(' ').Select(word => files.GetValueOrDefault(word, word)), "--json"];
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(args, console, new FakeProcessRunner());

        var schema = JsonNode.Parse(File.ReadAllText(Path.Combine(CliJsonSchemaTests.SchemaFolder, "error.json")))!.AsObject();
        var problems = JsonSchemaValidator.Validate(schema, JsonNode.Parse(console.OutputText));
        await Assert.That(problems.Count == 0).IsTrue();

        using var document = JsonDocument.Parse(console.OutputText);
        return (exitCode, document.RootElement.GetProperty("error").Clone(), console);
    }
}
