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

    [Test]
    public async Task Piped_dot_is_read_from_standard_input()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", "run topological-sort --input - --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("order").EnumerateArray().Select(vertex => vertex.GetString()!)).IsEquivalentTo(["a", "b"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Piped_gml_is_detected_from_its_content()
    {
        var (exitCode, console) = await RunAsync(Gml, "inspect --input - --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(2);
    }

    [Test]
    public async Task Undetectable_input_is_a_usage_error_that_hints_at_input_format()
    {
        var (exitCode, console) = await RunAsync("just some words", "inspect --input - --json");

        using var document = JsonDocument.Parse(console.OutputText);
        var error = document.RootElement.GetProperty("error");
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("usage-error");
        await Assert.That(error.GetProperty("hint").GetString()).Contains("--input-format");
    }

    [Test]
    public async Task Input_format_overrides_the_file_extension()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("graph.gml", "digraph { a -> b; b -> c; }");

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} --input-format dot --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(3);
    }

    [Test]
    public async Task Input_format_is_applied_to_standard_input()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", "inspect --input - --input-format gml --json");

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(console.OutputText).Contains("graph-parse-error");
    }

    [Test]
    public async Task Unknown_input_format_is_a_usage_error()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", "inspect --input - --input-format yaml");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("graphml, dot, gml, json or edge-list");
    }

    [Test]
    public async Task Convert_from_standard_input_without_output_prints_the_text()
    {
        var (exitCode, console) = await RunAsync(Gml, "convert --input - --to dot");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).StartsWith("digraph");
        await Assert.That(console.OutputText).Contains("\"1\" -> \"2\"");
    }

    [Test]
    public async Task Convert_from_standard_input_with_json_writes_no_file()
    {
        var (exitCode, console) = await RunAsync(Gml, "convert --input - --to graphml --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("outputPath").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(document.RootElement.GetProperty("text").GetString()).StartsWith("<graphml");
    }

    [Test]
    [Arguments("render --input - --format dot")]
    [Arguments("view --input - --no-open")]
    public async Task Writing_a_file_from_standard_input_needs_an_output_path(string commandLine)
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", commandLine);

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("--output");
    }

    [Test]
    public async Task Render_from_standard_input_writes_the_named_output()
    {
        using var temp = new TempDirectory();
        var output = temp.GetPath("out.dot");

        var (exitCode, _) = await RunAsync("digraph { a -> b }", $"render --input - --output {output}");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(File.ReadAllText(output)).Contains("\"a\" -> \"b\"");
    }

    private static async Task<(int ExitCode, RecordingConsole Console)> RunAsync(string standardInput, string commandLine)
    {
        var console = new RecordingConsole { Input = new StringReader(standardInput) };
        var exitCode = await GraphCli.RunAsync(commandLine.Split(' '), console, new FakeProcessRunner(), browser: new RecordingBrowser());
        return (exitCode, console);
    }
}
