using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>Exit codes and cancellation of the command line itself, as the <c>graph</c> tool 1.0.0 has them.</summary>
[Collection(nameof(GraphCliTests))]
public sealed class CliCompatibilityTests
{
    private const string Graph = """
        digraph G {
          A -> B [weight=1];
          B -> C [weight=2];
        }
        """;

    [Theory]
    [InlineData(129, "--help")]
    [InlineData(129, "-h")]
    [InlineData(129, "run --help")]
    [InlineData(129, "inspect --help")]
    [InlineData(129, "inspect --input g.dot --colour")]
    [InlineData(129, "inspect --colour")]
    [InlineData(1, "frobnicate")]
    [InlineData(1, "run frobnicate")]
    [InlineData(1, "frobnicate --help")]
    [InlineData(1, "inspect")]
    [InlineData(1, "inspect --input")]
    [InlineData(1, "run isomorphism g.dot")]
    [InlineData(1, "run pagerank --input g.dot --max-iterations many")]
    [InlineData(0, "")]
    [InlineData(0, "run")]
    [InlineData(0, "generate")]
    [InlineData(0, "--version")]
    public async Task Command_line_exits_with_the_1_0_0_code(int expected, string commandLine)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Graph);
        string[] args = [.. commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => word == "g.dot" ? input : word)];

        var exitCode = await GraphCli.RunAsync(args, new RecordingConsole(), new FakeProcessRunner(), browser: new RecordingBrowser());

        Assert.Equal(expected, exitCode);
    }

    [Fact]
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

        Assert.Equal(0, exitCode);
        Assert.Contains("Stopped.", console.OutputText, StringComparison.Ordinal);
    }
}
