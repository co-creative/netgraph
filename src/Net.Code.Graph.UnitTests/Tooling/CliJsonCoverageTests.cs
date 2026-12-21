using System.CommandLine;
using System.Text.Json;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>--json</c> on the commands that write files or text: generate, convert, render and view.</summary>
public sealed class CliJsonCoverageTests
{
    private const string Graph = """
        digraph G {
          A -> B [weight=1];
          B -> C [weight=2];
        }
        """;

    [Test]
    public async Task Every_command_accepts_json()
    {
        var root = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());

        // 'graph mcp' speaks the Model Context Protocol on standard output instead.
        foreach (var command in Leaves(root).Where(command => command.Name != "mcp"))
        {
            await Assert.That(command.Options).Contains(option => option.Name == "--json");
        }
    }

    [Test]
    public async Task Generate_returns_the_dot_text_and_its_size()
    {
        var (exitCode, payload, console) = await RunAsync("generate cycle --vertices 4");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("command").GetString()).IsEqualTo("generate cycle");
        await Assert.That(payload.GetProperty("format").GetString()).IsEqualTo("dot");
        await Assert.That(payload.GetProperty("text").GetString()).StartsWith("graph \"G\" {");
        await Assert.That(payload.GetProperty("vertexCount").GetInt32()).IsEqualTo(4);
        await Assert.That(payload.GetProperty("edgeCount").GetInt32()).IsEqualTo(4);
        await Assert.That(payload.GetProperty("outputPath").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(console.ErrorLines).IsEmpty();
    }

    [Test]
    public async Task Generate_to_a_file_returns_its_path()
    {
        using var temp = new TempDirectory();
        var output = temp.GetPath("ring.dot");

        var (exitCode, payload, _) = await RunAsync($"generate cycle --vertices 3 --directed --output {output}");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("outputPath").GetString()).IsEqualTo(output);
        await Assert.That(payload.GetProperty("text").GetString()).IsEqualTo(File.ReadAllText(output));
        await Assert.That(payload.GetProperty("text").GetString()).StartsWith("digraph");
    }

    [Test]
    public async Task Convert_returns_the_converted_text_and_writes_the_file()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var output = temp.GetPath("g.graphml");

        var (exitCode, payload, console) = await RunAsync($"convert --input {input} --to graphml --output {output}");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("command").GetString()).IsEqualTo("convert");
        await Assert.That(payload.GetProperty("format").GetString()).IsEqualTo("graphml");
        await Assert.That(payload.GetProperty("vertexCount").GetInt32()).IsEqualTo(3);
        await Assert.That(payload.GetProperty("edgeCount").GetInt32()).IsEqualTo(2);
        await Assert.That(payload.GetProperty("outputPath").GetString()).IsEqualTo(output);
        await Assert.That(payload.GetProperty("text").GetString()).IsEqualTo(File.ReadAllText(output));
        await Assert.That(console.ErrorLines).IsEmpty();
    }

    [Test]
    public async Task Render_returns_the_written_path()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var output = temp.GetPath("out.dot");

        var (exitCode, payload, _) = await RunAsync($"render --input {input} --output {output}");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("command").GetString()).IsEqualTo("render");
        await Assert.That(payload.GetProperty("format").GetString()).IsEqualTo("dot");
        await Assert.That(payload.GetProperty("layout").GetString()).IsEqualTo("graphviz");
        await Assert.That(payload.GetProperty("outputPath").GetString()).IsEqualTo(output);
        await Assert.That(File.Exists(output)).IsTrue();
    }

    [Test]
    public async Task Render_without_graphviz_is_a_missing_dependency_with_a_hint()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var processRunner = new FakeProcessRunner { OnRunAsync = static (_, _, _) => throw new FileNotFoundException("dot") };

        var (exitCode, payload, console) = await RunAsync($"render --input {input} --format svg", processRunner);

        var error = payload.GetProperty("error");
        await Assert.That(exitCode).IsEqualTo(5);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("dependency-missing");
        await Assert.That(error.GetProperty("exitCode").GetInt32()).IsEqualTo(5);
        await Assert.That(error.GetProperty("hint").GetString()).Contains("--layout msagl");
        await Assert.That(console.ErrorText).Contains("Graphviz 'dot' executable was not found");
    }

    [Test]
    public async Task Failing_graphviz_is_a_runtime_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var processRunner = new FakeProcessRunner
        {
            OnRunAsync = static (_, _, _) => Task.FromResult(new ProcessRunResult(2, string.Empty, "syntax error")),
        };

        var (exitCode, payload, _) = await RunAsync($"render --input {input} --format png", processRunner);

        var error = payload.GetProperty("error");
        await Assert.That(exitCode).IsEqualTo(6);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("runtime-error");
        await Assert.That(error.GetProperty("message").GetString()).Contains("syntax error");
        await Assert.That(error.GetProperty("hint").ValueKind).IsEqualTo(JsonValueKind.Null);
    }

    [Test]
    public async Task Unwritable_output_is_an_io_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var blocker = temp.WriteFile("blocker", "a file where a folder should be");

        var (exitCode, payload, _) = await RunAsync($"convert --input {input} --to gml --output {Path.Combine(blocker, "g.gml")}");

        await Assert.That(exitCode).IsEqualTo(2);
        await Assert.That(payload.GetProperty("error").GetProperty("code").GetString()).IsEqualTo("io-error");
    }

    [Test]
    public async Task View_returns_the_written_page()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var browser = new RecordingBrowser();

        var (exitCode, payload, _) = await RunAsync($"view {input} --no-open", browser: browser);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("command").GetString()).IsEqualTo("view");
        await Assert.That(payload.GetProperty("outputPath").GetString()).IsEqualTo(Path.ChangeExtension(input, ".html"));
        await Assert.That(payload.GetProperty("url").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(browser.Opened).IsEmpty();
    }

    [Test]
    public async Task Live_view_returns_its_address_and_keeps_progress_off_standard_output()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var console = new RecordingConsole();
        var browser = new SignallingBrowser();
        using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(1));

        var run = GraphCli.RunAsync(["view", "--input", input, "--live", "--json"], console, new FakeProcessRunner(), stop.Token, browser);
        var opened = await browser.Opened.WaitAsync(TimeSpan.FromSeconds(30));
        await stop.CancelAsync();
        var exitCode = await run.WaitAsync(TimeSpan.FromSeconds(30));

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("url").GetString()).IsEqualTo(opened);
        await Assert.That(document.RootElement.GetProperty("outputPath").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(console.ErrorText).Contains("Stopped.");
    }

    internal static IEnumerable<Command> Leaves(Command command) =>
        command.Subcommands.Count == 0 ? [command] : command.Subcommands.SelectMany(Leaves);

    private static async Task<(int ExitCode, JsonElement Payload, RecordingConsole Console)> RunAsync(
        string commandLine,
        IProcessRunner? processRunner = null,
        IBrowserLauncher? browser = null)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(
            [.. commandLine.Split(' '), "--json"],
            console,
            processRunner ?? new FakeProcessRunner(),
            browser: browser ?? new RecordingBrowser());

        using var document = JsonDocument.Parse(console.OutputText);
        return (exitCode, document.RootElement.Clone(), console);
    }
}
