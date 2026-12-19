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

    [Fact]
    public async Task Usage_error_has_code_exit_code_and_message()
    {
        var (exitCode, error, console) = await RunAsync("run pagerank --input g.dot --damping 2");

        Assert.Equal(1, exitCode);
        Assert.Equal("usage-error", error.GetProperty("code").GetString());
        Assert.Equal(1, error.GetProperty("exitCode").GetInt32());
        Assert.Equal("damping must be between 0 and 1.", error.GetProperty("message").GetString());
        Assert.Equal(JsonValueKind.Null, error.GetProperty("hint").ValueKind);
        Assert.False(error.TryGetProperty("location", out _));
        Assert.Equal("damping must be between 0 and 1.", console.ErrorText);
    }

    [Fact]
    public async Task Unknown_vertex_is_an_algorithm_error_with_a_hint()
    {
        var (exitCode, error, console) = await RunAsync("run shortest-path --input g.dot --source A --target Z");

        Assert.Equal(4, exitCode);
        Assert.Equal("algorithm-error", error.GetProperty("code").GetString());
        Assert.Equal(4, error.GetProperty("exitCode").GetInt32());
        Assert.Contains("'Z'", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Contains("graph run components --input ", error.GetProperty("hint").GetString(), StringComparison.Ordinal);
        Assert.Equal("Target vertex 'Z' was not found.", console.ErrorText);
    }

    [Fact]
    public async Task Negative_weight_with_dijkstra_hints_at_bellman_ford()
    {
        var (exitCode, error, _) = await RunAsync("run shortest-path --input g.dot --source A --target C");

        Assert.Equal(4, exitCode);
        Assert.Equal("algorithm-error", error.GetProperty("code").GetString());
        Assert.Contains("--algorithm bellman-ford", error.GetProperty("hint").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cycle_in_a_transitive_reduction_hints_at_topological_sort()
    {
        var (exitCode, error, _) = await RunAsync("run transitive-reduction --input cycle.dot");

        Assert.Equal(4, exitCode);
        Assert.Contains("graph run topological-sort --input ", error.GetProperty("hint").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Parse_error_in_dot_names_the_line()
    {
        var (exitCode, error, console) = await RunAsync("inspect --input broken.dot");

        Assert.Equal(3, exitCode);
        Assert.Equal("graph-parse-error", error.GetProperty("code").GetString());
        Assert.Equal(3, error.GetProperty("exitCode").GetInt32());
        Assert.Equal(4, error.GetProperty("location").GetProperty("line").GetInt32());
        Assert.Equal(8, error.GetProperty("location").GetProperty("column").GetInt32());
        Assert.Equal(error.GetProperty("message").GetString(), console.ErrorText);
    }

    [Fact]
    public async Task Parse_error_in_graphml_names_the_line_and_column()
    {
        var (exitCode, error, _) = await RunAsync("inspect --input broken.graphml");

        Assert.Equal(3, exitCode);
        Assert.Equal("graph-parse-error", error.GetProperty("code").GetString());
        // The XML reader notices the unclosed <node> at the end tag on line 4.
        Assert.Equal(4, error.GetProperty("location").GetProperty("line").GetInt32());
        Assert.True(error.GetProperty("location").GetProperty("column").GetInt32() > 0);
    }

    [Fact]
    public async Task Parse_error_in_an_edge_list_names_the_line_only()
    {
        var (exitCode, error, _) = await RunAsync("inspect --input broken.csv");

        Assert.Equal(3, exitCode);
        Assert.Equal(3, error.GetProperty("location").GetProperty("line").GetInt32());
        Assert.False(error.GetProperty("location").TryGetProperty("column", out _));
    }

    [Fact]
    public async Task Parse_error_without_a_known_place_has_no_location()
    {
        var (exitCode, error, _) = await RunAsync("inspect --input unclosed.dot");

        Assert.Equal(3, exitCode);
        Assert.False(error.TryGetProperty("location", out _));
    }

    [Fact]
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
        Assert.Equal(2, exitCode);
        Assert.Equal("io-error", document.RootElement.GetProperty("error").GetProperty("code").GetString());
        Assert.Equal(2, document.RootElement.GetProperty("error").GetProperty("exitCode").GetInt32());
    }

    [Fact]
    public async Task Error_payload_is_versioned_and_names_the_command()
    {
        using var temp = new TempDirectory();
        var console = new RecordingConsole();

        await GraphCli.RunAsync(["run", "topological-sort", "--input", temp.GetPath("missing.dot"), "--json"], console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(["schemaVersion", "command", "error"], document.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("run topological-sort", document.RootElement.GetProperty("command").GetString());
    }

    [Theory]
    [InlineData(1, "run shortest-path --input g.dot --source A")]
    [InlineData(1, "run pagerank --input g.dot --max-iterations many")]
    [InlineData(129, "run pagerank --input g.dot --colour")]
    public async Task Command_line_error_with_json_writes_an_error_payload(int expected, string commandLine)
    {
        var (exitCode, error, console) = await RunAsync(commandLine);

        Assert.Equal(expected, exitCode);
        Assert.Equal("usage-error", error.GetProperty("code").GetString());
        Assert.Equal(expected, error.GetProperty("exitCode").GetInt32());
        Assert.Contains("graph run ", error.GetProperty("hint").GetString(), StringComparison.Ordinal);
        Assert.NotEmpty(console.ErrorLines);
    }

    [Fact]
    public async Task Without_json_a_failure_writes_nothing_to_standard_output()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "shortest-path", "--input", input, "--source", "A", "--target", "Z"], console, new FakeProcessRunner());

        Assert.Equal(4, exitCode);
        Assert.Empty(console.OutputLines);
        Assert.Equal("Target vertex 'Z' was not found.", console.ErrorText);
    }

    [Fact]
    public void HintsNameRealCommands()
    {
        var root = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());
        var hints = typeof(GraphCli).GetNestedType("CliHints", BindingFlags.NonPublic)!
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Select(method => (string)method.Invoke(null, [.. method.GetParameters().Select(parameter => (object)SampleArgument(parameter.Name!))])!)
            .Concat(typeof(GraphCli).GetNestedType("CliHints", BindingFlags.NonPublic)!
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Select(property => (string)property.GetValue(null)!))
            .ToArray();

        Assert.NotEmpty(hints);
        foreach (var hint in hints)
        {
            var commands = QuotedCommand().Matches(hint).Select(match => match.Groups[1].Value).ToArray();
            Assert.True(commands.Length > 0 || hint.Contains("'--", StringComparison.Ordinal), $"The hint names no command or option: {hint}");
            foreach (var command in commands)
            {
                var parse = root.Parse(command);
                Assert.True(parse.UnmatchedTokens.Count == 0, $"'{command}' in the hint '{hint}' is not a command of the tool.");
                Assert.All(
                    command.Split(' ').Where(word => word.StartsWith("--", StringComparison.Ordinal) && word != "--help"),
                    option => Assert.Contains(parse.CommandResult.Command.Options, known => known.Name == option));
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
        Assert.True(problems.Count == 0, string.Join("; ", problems));

        using var document = JsonDocument.Parse(console.OutputText);
        return (exitCode, document.RootElement.GetProperty("error").Clone(), console);
    }
}
