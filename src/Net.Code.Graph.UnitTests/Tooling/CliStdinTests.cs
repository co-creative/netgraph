using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>--input -</c> reads the graph from standard input; <c>--input-format</c> names its format.</summary>
public sealed class CliStdinTests
{
    private const string Gml = """
        graph [
          directed 1
          node [ id 1 label "a" ]
          node [ id 2 label "b" ]
          edge [ source 1 target 2 ]
        ]
        """;

    [Fact]
    public async Task Piped_dot_is_read_from_standard_input()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", "run topological-sort --input - --json");

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal(["a", "b"], document.RootElement.GetProperty("order").EnumerateArray().Select(vertex => vertex.GetString()));
    }

    [Fact]
    public async Task Piped_gml_is_detected_from_its_content()
    {
        var (exitCode, console) = await RunAsync(Gml, "inspect --input - --json");

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal(2, document.RootElement.GetProperty("vertexCount").GetInt32());
    }

    [Fact]
    public async Task Undetectable_input_is_a_usage_error_that_hints_at_input_format()
    {
        var (exitCode, console) = await RunAsync("just some words", "inspect --input - --json");

        using var document = JsonDocument.Parse(console.OutputText);
        var error = document.RootElement.GetProperty("error");
        Assert.Equal(1, exitCode);
        Assert.Equal("usage-error", error.GetProperty("code").GetString());
        Assert.Contains("--input-format", error.GetProperty("hint").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Input_format_overrides_the_file_extension()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("graph.gml", "digraph { a -> b; b -> c; }");

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} --input-format dot --json");

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal(3, document.RootElement.GetProperty("vertexCount").GetInt32());
    }

    [Fact]
    public async Task Input_format_is_applied_to_standard_input()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", "inspect --input - --input-format gml --json");

        Assert.Equal(3, exitCode);
        Assert.Contains("graph-parse-error", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_input_format_is_a_usage_error()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", "inspect --input - --input-format yaml");

        Assert.Equal(1, exitCode);
        Assert.Contains("graphml, dot, gml, json or edge-list", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_from_standard_input_without_output_prints_the_text()
    {
        var (exitCode, console) = await RunAsync(Gml, "convert --input - --to dot");

        Assert.Equal(0, exitCode);
        Assert.StartsWith("digraph", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("\"1\" -> \"2\"", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_from_standard_input_with_json_writes_no_file()
    {
        var (exitCode, console) = await RunAsync(Gml, "convert --input - --to graphml --json");

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("outputPath").ValueKind);
        Assert.StartsWith("<graphml", document.RootElement.GetProperty("text").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("render --input - --format dot")]
    [InlineData("view --input - --no-open")]
    public async Task Writing_a_file_from_standard_input_needs_an_output_path(string commandLine)
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", commandLine);

        Assert.Equal(1, exitCode);
        Assert.Contains("--output", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Render_from_standard_input_writes_the_named_output()
    {
        using var temp = new TempDirectory();
        var output = temp.GetPath("out.dot");

        var (exitCode, _) = await RunAsync("digraph { a -> b }", $"render --input - --output {output}");

        Assert.Equal(0, exitCode);
        Assert.Contains("\"a\" -> \"b\"", File.ReadAllText(output), StringComparison.Ordinal);
    }

    private static async Task<(int ExitCode, RecordingConsole Console)> RunAsync(string standardInput, string commandLine)
    {
        var console = new RecordingConsole { Input = new StringReader(standardInput) };
        var exitCode = await GraphCli.RunAsync(commandLine.Split(' '), console, new FakeProcessRunner(), browser: new RecordingBrowser());
        return (exitCode, console);
    }
}
