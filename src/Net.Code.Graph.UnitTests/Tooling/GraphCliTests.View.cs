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

    [Fact]
    public async Task View_live_serves_the_page_and_routes_until_cancelled()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();
        var browser = new SignallingBrowser();
        using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(1));

        var run = GraphCli.RunAsync(["view", inputPath, "--live"], console, new FakeProcessRunner(), stop.Token, browser);
        var url = new Uri(await browser.Opened.WaitAsync(TimeSpan.FromSeconds(30)));
        using (var http = new HttpClient())
        {
            var data = GraphViewTests.Data(await http.GetStringAsync(url));
            Assert.True(data.GetProperty("routes").GetProperty("live").GetBoolean());
            Assert.True(data.GetProperty("weighted").GetBoolean());

            var tree = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync(new Uri(url, "tree?from=0"))).RootElement;
            Assert.True(tree.GetProperty("available").GetBoolean());
        }

        await stop.CancelAsync();
        var exitCode = await run.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(0, exitCode);
        Assert.Equal("127.0.0.1", url.Host);
        Assert.Contains(url.AbsoluteUri, console.OutputText, StringComparison.Ordinal);
        Assert.Contains("Stopped.", console.OutputText, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.ChangeExtension(inputPath, ".html")));
    }

    [Fact]
    public async Task View_live_with_an_output_file_fails_clearly()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--live", "--output", "x.html"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        Assert.Equal(1, exitCode);
        Assert.Contains("--output does not apply with --live", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task View_live_without_an_input_fails_before_serving()
    {
        var console = new RecordingConsole();
        var browser = new RecordingBrowser();

        var exitCode = await GraphCli.RunAsync(["view", "--live"], console, new FakeProcessRunner(), browser: browser);

        Assert.Equal(1, exitCode);
        Assert.Empty(browser.Opened);
        Assert.Contains("Specify the input file", console.ErrorText, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("webgl", "webgl")]
    [InlineData("CANVAS", "canvas")]
    [InlineData("auto", "canvas")]
    public async Task View_renderer_option_chooses_how_the_page_draws(string option, string expected)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--no-open", "--renderer", option], new RecordingConsole(), new FakeProcessRunner(), browser: new RecordingBrowser());

        Assert.Equal(0, exitCode);
        Assert.Equal(expected, GraphViewTests.Data(File.ReadAllText(Path.ChangeExtension(inputPath, ".html"))).GetProperty("renderer").GetString());
    }

    [Fact]
    public async Task View_with_an_unknown_renderer_fails_clearly()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--no-open", "--renderer", "vulkan"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        Assert.Equal(1, exitCode);
        Assert.Contains("Renderer must be one of: auto, canvas, webgl.", console.ErrorText, StringComparison.Ordinal);
    }

    /// <summary>Completes <see cref="Opened"/> with the address the command asks to open.</summary>
    private sealed class SignallingBrowser : IBrowserLauncher
    {
        private readonly TaskCompletionSource<string> _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<string> Opened => _opened.Task;

        public bool TryOpen(string path)
        {
            _opened.TrySetResult(path);
            return true;
        }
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
