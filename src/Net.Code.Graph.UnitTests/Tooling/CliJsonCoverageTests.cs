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

    [Fact]
    public void Every_command_accepts_json()
    {
        var root = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());

        // 'graph mcp' speaks the Model Context Protocol on standard output instead.
        Assert.All(Leaves(root).Where(command => command.Name != "mcp"), command => Assert.Contains(command.Options, option => option.Name == "--json"));
    }

    [Fact]
    public async Task Generate_returns_the_dot_text_and_its_size()
    {
        var (exitCode, payload, console) = await RunAsync("generate cycle --vertices 4");

        Assert.Equal(0, exitCode);
        Assert.Equal("generate cycle", payload.GetProperty("command").GetString());
        Assert.Equal("dot", payload.GetProperty("format").GetString());
        Assert.StartsWith("graph \"G\" {", payload.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Equal(4, payload.GetProperty("vertexCount").GetInt32());
        Assert.Equal(4, payload.GetProperty("edgeCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("outputPath").ValueKind);
        Assert.Empty(console.ErrorLines);
    }

    [Fact]
    public async Task Generate_to_a_file_returns_its_path()
    {
        using var temp = new TempDirectory();
        var output = temp.GetPath("ring.dot");

        var (exitCode, payload, _) = await RunAsync($"generate cycle --vertices 3 --directed --output {output}");

        Assert.Equal(0, exitCode);
        Assert.Equal(output, payload.GetProperty("outputPath").GetString());
        Assert.Equal(File.ReadAllText(output), payload.GetProperty("text").GetString());
        Assert.StartsWith("digraph", payload.GetProperty("text").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_returns_the_converted_text_and_writes_the_file()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var output = temp.GetPath("g.graphml");

        var (exitCode, payload, console) = await RunAsync($"convert --input {input} --to graphml --output {output}");

        Assert.Equal(0, exitCode);
        Assert.Equal("convert", payload.GetProperty("command").GetString());
        Assert.Equal("graphml", payload.GetProperty("format").GetString());
        Assert.Equal(3, payload.GetProperty("vertexCount").GetInt32());
        Assert.Equal(2, payload.GetProperty("edgeCount").GetInt32());
        Assert.Equal(output, payload.GetProperty("outputPath").GetString());
        Assert.Equal(File.ReadAllText(output), payload.GetProperty("text").GetString());
        Assert.Empty(console.ErrorLines);
    }

    [Fact]
    public async Task Render_returns_the_written_path()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var output = temp.GetPath("out.dot");

        var (exitCode, payload, _) = await RunAsync($"render --input {input} --output {output}");

        Assert.Equal(0, exitCode);
        Assert.Equal("render", payload.GetProperty("command").GetString());
        Assert.Equal("dot", payload.GetProperty("format").GetString());
        Assert.Equal("graphviz", payload.GetProperty("layout").GetString());
        Assert.Equal(output, payload.GetProperty("outputPath").GetString());
        Assert.True(File.Exists(output));
    }

    [Fact]
    public async Task Render_without_graphviz_is_a_missing_dependency_with_a_hint()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var processRunner = new FakeProcessRunner { OnRunAsync = static (_, _, _) => throw new FileNotFoundException("dot") };

        var (exitCode, payload, console) = await RunAsync($"render --input {input} --format svg", processRunner);

        var error = payload.GetProperty("error");
        Assert.Equal(5, exitCode);
        Assert.Equal("dependency-missing", error.GetProperty("code").GetString());
        Assert.Equal(5, error.GetProperty("exitCode").GetInt32());
        Assert.Contains("--layout msagl", error.GetProperty("hint").GetString(), StringComparison.Ordinal);
        Assert.Contains("Graphviz 'dot' executable was not found", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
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
        Assert.Equal(6, exitCode);
        Assert.Equal("runtime-error", error.GetProperty("code").GetString());
        Assert.Contains("syntax error", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Equal(JsonValueKind.Null, error.GetProperty("hint").ValueKind);
    }

    [Fact]
    public async Task Unwritable_output_is_an_io_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var blocker = temp.WriteFile("blocker", "a file where a folder should be");

        var (exitCode, payload, _) = await RunAsync($"convert --input {input} --to gml --output {Path.Combine(blocker, "g.gml")}");

        Assert.Equal(2, exitCode);
        Assert.Equal("io-error", payload.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task View_returns_the_written_page()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var browser = new RecordingBrowser();

        var (exitCode, payload, _) = await RunAsync($"view {input} --no-open", browser: browser);

        Assert.Equal(0, exitCode);
        Assert.Equal("view", payload.GetProperty("command").GetString());
        Assert.Equal(Path.ChangeExtension(input, ".html"), payload.GetProperty("outputPath").GetString());
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("url").ValueKind);
        Assert.Empty(browser.Opened);
    }

    [Fact]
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
        Assert.Equal(0, exitCode);
        Assert.Equal(opened, document.RootElement.GetProperty("url").GetString());
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("outputPath").ValueKind);
        Assert.Contains("Stopped.", console.ErrorText, StringComparison.Ordinal);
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
