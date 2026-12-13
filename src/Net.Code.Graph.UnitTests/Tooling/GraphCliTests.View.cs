using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Infrastructure;
using Net.Code.Graph.UnitTests.Visualization;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    [Fact]
    public async Task View_writes_html_next_to_the_input_and_opens_it()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();
        var browser = new RecordingBrowser();

        var exitCode = await GraphCli.RunAsync(["view", inputPath], console, new FakeProcessRunner(), browser: browser);

        Assert.Equal(0, exitCode);
        var outputPath = Path.ChangeExtension(inputPath, ".html");
        Assert.Equal([Path.GetFullPath(outputPath)], browser.Opened);
        var data = GraphViewTests.Data(File.ReadAllText(outputPath));
        Assert.Equal("routes", data.GetProperty("title").GetString());
        Assert.True(data.GetProperty("weighted").GetBoolean());
        Assert.Equal([1d, 2d, 10d], data.GetProperty("edgeWeight").EnumerateArray().Select(w => w.GetDouble()));
    }

    [Fact]
    public async Task View_with_no_open_does_not_start_a_browser()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var outputPath = Path.Combine(Path.GetDirectoryName(inputPath)!, "out.html");
        var browser = new RecordingBrowser();

        var exitCode = await GraphCli.RunAsync(
            ["view", inputPath, "--output", outputPath, "--no-open", "--title", "Mine"],
            new RecordingConsole(),
            new FakeProcessRunner(),
            browser: browser);

        Assert.Equal(0, exitCode);
        Assert.Empty(browser.Opened);
        Assert.Equal("Mine", GraphViewTests.Data(File.ReadAllText(outputPath)).GetProperty("title").GetString());
    }

    [Fact]
    public async Task View_reports_when_no_browser_can_start()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath], console, new FakeProcessRunner(), browser: new RecordingBrowser { Succeeds = false });

        Assert.Equal(0, exitCode);
        Assert.Contains("open the file above manually", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task View_with_a_missing_weight_key_fails_clearly()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--weight-key", "cost", "--no-open"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        Assert.NotEqual(0, exitCode);
        Assert.Contains("missing required weight key 'cost'", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task View_accepts_the_input_as_an_option_like_the_other_commands()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var browser = new RecordingBrowser();

        var exitCode = await GraphCli.RunAsync(["view", "--input", inputPath, "--no-open"], new RecordingConsole(), new FakeProcessRunner(), browser: browser);

        Assert.Equal(0, exitCode);
        Assert.Empty(browser.Opened);
        Assert.Equal("routes", GraphViewTests.Data(File.ReadAllText(Path.ChangeExtension(inputPath, ".html"))).GetProperty("title").GetString());
    }

    [Fact]
    public async Task View_without_an_input_fails_clearly()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", "--no-open"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        Assert.NotEqual(0, exitCode);
        Assert.Contains("Specify the input file", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task View_with_both_input_forms_fails_clearly()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--input", inputPath, "--no-open"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        Assert.NotEqual(0, exitCode);
        Assert.Contains("either as an argument or with --input, not both", console.ErrorText, StringComparison.Ordinal);
    }

    private sealed class RecordingBrowser : IBrowserLauncher
    {
        public List<string> Opened { get; } = [];

        public bool Succeeds { get; init; } = true;

        public bool TryOpen(string path)
        {
            if (Succeeds)
            {
                Opened.Add(path);
            }

            return Succeeds;
        }
    }
}
