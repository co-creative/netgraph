using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>Exit codes and cancellation of the command line itself, as the <c>graph</c> tool 1.0.0 has them.</summary>
public sealed class CliCompatibilityTests
{
    private const string Graph = """
        digraph G {
          A -> B [weight=1];
          B -> C [weight=2];
        }
        """;

    [Test]
    [Arguments(129, "--help")]
    [Arguments(129, "-h")]
    [Arguments(129, "run --help")]
    [Arguments(129, "inspect --help")]
    [Arguments(129, "inspect --input g.dot --colour")]
    [Arguments(129, "inspect --colour")]
    [Arguments(1, "frobnicate")]
    [Arguments(1, "run frobnicate")]
    [Arguments(1, "frobnicate --help")]
    [Arguments(1, "inspect")]
    [Arguments(1, "inspect --input")]
    [Arguments(1, "run isomorphism g.dot")]
    [Arguments(1, "run pagerank --input g.dot --max-iterations many")]
    [Arguments(0, "")]
    [Arguments(0, "run")]
    [Arguments(0, "generate")]
    [Arguments(0, "--version")]
    public async Task Command_line_exits_with_the_1_0_0_code(int expected, string commandLine)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        string[] args = [.. commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => word == "g.dot" ? input : word)];

        var exitCode = await GraphCli.RunAsync(args, new RecordingConsole(), new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsEqualTo(expected);
    }

    [Test]
    public async Task Unknown_option_prints_the_error_and_suggestions_to_standard_error_only()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["inspect", "--input", input, "--jsn"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(129);
        await Assert.That(console.ErrorText).Contains("--jsn");
        await Assert.That(console.ErrorText).Contains("--json");
        foreach (var line in console.OutputLines)
        {
            await Assert.That(string.IsNullOrWhiteSpace(line)).IsTrue();
        }
    }

    [Test]
    public async Task Unknown_command_with_help_reports_the_command()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["frobnicate", "--help"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("'frobnicate'");
    }

    [Test]
    public async Task Help_for_run_lists_its_commands()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "--help"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(129);
        await Assert.That(console.OutputText).Contains("shortest-path");
        await Assert.That(console.OutputText).Contains("topological-sort");
        await Assert.That(console.ErrorLines).IsEmpty();
    }

    [Test]
    public async Task Cancelling_a_live_view_stops_it_with_exit_code_0()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        var console = new RecordingConsole();
        var browser = new SignallingBrowser();
        using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(1));

        var run = GraphCli.RunAsync(["view", "--input", input, "--live"], console, new FakeProcessRunner(), stop.Token, browser);
        await browser.Opened.WaitAsync(TimeSpan.FromSeconds(30));
        await stop.CancelAsync();
        var exitCode = await run.WaitAsync(TimeSpan.FromSeconds(30));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("Stopped.");
    }
}
