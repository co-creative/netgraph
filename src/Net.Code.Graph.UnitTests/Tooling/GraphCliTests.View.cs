using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Infrastructure;
using Net.Code.Graph.UnitTests.Visualization;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    [Test]
    public async Task View_writes_html_next_to_the_input_and_opens_it()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();
        var browser = new RecordingBrowser();

        var exitCode = await GraphCli.RunAsync(["view", inputPath], console, new FakeProcessRunner(), browser: browser);

        await Assert.That(exitCode).IsEqualTo(0);
        var outputPath = Path.ChangeExtension(inputPath, ".html");
        await Assert.That(browser.Opened).IsEquivalentTo([Path.GetFullPath(outputPath)], CollectionOrdering.Matching);
        var data = GraphViewTests.Data(File.ReadAllText(outputPath));
        await Assert.That(data.GetProperty("title").GetString()).IsEqualTo("routes");
        await Assert.That(data.GetProperty("weighted").GetBoolean()).IsTrue();
        await Assert.That(data.GetProperty("edgeWeight").EnumerateArray().Select(w => w.GetDouble())).IsEquivalentTo([1d, 2d, 10d], CollectionOrdering.Matching);
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(browser.Opened).IsEmpty();
        await Assert.That(GraphViewTests.Data(File.ReadAllText(outputPath)).GetProperty("title").GetString()).IsEqualTo("Mine");
    }

    [Test]
    public async Task View_reports_when_no_browser_can_start()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath], console, new FakeProcessRunner(), browser: new RecordingBrowser { Succeeds = false });

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorText).Contains("open the file above manually");
    }

    [Test]
    public async Task View_with_a_missing_weight_key_fails_clearly()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--weight-key", "cost", "--no-open"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsNotEqualTo(0);
        await Assert.That(console.ErrorText).Contains("missing required weight key 'cost'");
    }

    [Test]
    public async Task View_accepts_the_input_as_an_option_like_the_other_commands()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var browser = new RecordingBrowser();

        var exitCode = await GraphCli.RunAsync(["view", "--input", inputPath, "--no-open"], new RecordingConsole(), new FakeProcessRunner(), browser: browser);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(browser.Opened).IsEmpty();
        await Assert.That(GraphViewTests.Data(File.ReadAllText(Path.ChangeExtension(inputPath, ".html"))).GetProperty("title").GetString()).IsEqualTo("routes");
    }

    [Test]
    public async Task View_without_an_input_fails_clearly()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", "--no-open"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsNotEqualTo(0);
        await Assert.That(console.ErrorText).Contains("Specify the input file");
    }

    [Test]
    public async Task View_with_both_input_forms_fails_clearly()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--input", inputPath, "--no-open"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsNotEqualTo(0);
        await Assert.That(console.ErrorText).Contains("either as an argument or with --input, not both");
    }

    [Test]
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
            await Assert.That(data.GetProperty("routes").GetProperty("live").GetBoolean()).IsTrue();
            await Assert.That(data.GetProperty("weighted").GetBoolean()).IsTrue();

            var tree = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync(new Uri(url, "tree?from=0"))).RootElement;
            await Assert.That(tree.GetProperty("available").GetBoolean()).IsTrue();
        }

        await stop.CancelAsync();
        var exitCode = await run.WaitAsync(TimeSpan.FromSeconds(30));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(url.Host).IsEqualTo("127.0.0.1");
        await Assert.That(console.OutputText).Contains(url.AbsoluteUri);
        await Assert.That(console.OutputText).Contains("Stopped.");
        await Assert.That(File.Exists(Path.ChangeExtension(inputPath, ".html"))).IsFalse();
    }

    [Test]
    public async Task View_live_with_an_output_file_fails_clearly()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--live", "--output", "x.html"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("--output does not apply with --live");
    }

    [Test]
    public async Task View_live_without_an_input_fails_before_serving()
    {
        var console = new RecordingConsole();
        var browser = new RecordingBrowser();

        var exitCode = await GraphCli.RunAsync(["view", "--live"], console, new FakeProcessRunner(), browser: browser);

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(browser.Opened).IsEmpty();
        await Assert.That(console.ErrorText).Contains("Specify the input file");
    }

    [Test]
    [Arguments("webgl", "webgl")]
    [Arguments("CANVAS", "canvas")]
    [Arguments("auto", "canvas")]
    public async Task View_renderer_option_chooses_how_the_page_draws(string option, string expected)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--no-open", "--renderer", option], new RecordingConsole(), new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(GraphViewTests.Data(File.ReadAllText(Path.ChangeExtension(inputPath, ".html"))).GetProperty("renderer").GetString()).IsEqualTo(expected);
    }

    [Test]
    public async Task View_with_an_unknown_renderer_fails_clearly()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("routes.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["view", inputPath, "--no-open", "--renderer", "vulkan"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("Renderer must be one of: auto, canvas, webgl.");
    }
}
