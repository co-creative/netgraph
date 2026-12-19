using System.Text.Json;
using Net.Code.Graph.Tool;
using Net.Code.Graph.UnitTests.Visualization;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>graph view --overlay</c> and <c>--highlight</c>, and <c>--view</c> on <c>run</c> and <c>solve</c>.</summary>
public sealed class CliViewOverlayTests
{
    private const string Routes = """
        digraph routes {
          A -> B [weight=2]; A -> C [weight=6]; B -> C [weight=2]; B -> D [weight=2]; C -> D [weight=2];
          C -> E [weight=4]; D -> E [weight=1]; D -> F [weight=7]; E -> F [weight=1];
        }
        """;

    private const string Cyclic = "digraph deps { app -> lib; lib -> util; util -> lib; util -> log; }";

    [Fact]
    public async Task A_piped_result_becomes_an_overlay_with_its_verdict()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var run = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--verify", "--json"]);
        var output = temp.GetPath("v.html");

        var view = await Run(["view", "--input", input, "--overlay", "-", "--no-open", "--output", output], stdin: run.Console.OutputText);

        Assert.Equal(0, view.ExitCode);
        var overlay = Assert.Single(Overlays(output));
        Assert.Equal("shortest-path", overlay.GetProperty("name").GetString());
        Assert.Equal("path", overlay.GetProperty("kind").GetString());
        Assert.Equal(5, overlay.GetProperty("vertices").GetArrayLength());
        Assert.True(overlay.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal("optimal", overlay.GetProperty("verification").GetProperty("claim").GetString());
    }

    [Fact]
    public async Task Overlay_files_can_be_repeated_and_names_stay_unique()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var path = temp.WriteFile("path.json", (await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--json"])).Console.OutputText);
        var other = temp.WriteFile("other.json", (await Run(["run", "shortest-path", "--input", input, "--source", "B", "--target", "E", "--json"])).Console.OutputText);
        var tree = temp.WriteFile("tree.json", (await Run(["run", "spanning-tree", "--input", input, "--json"])).Console.OutputText);
        var output = temp.GetPath("v.html");

        var view = await Run(["view", input, "--overlay", path, "--overlay", other, "--overlay", tree, "--no-open", "--output", output]);

        Assert.Equal(0, view.ExitCode);
        Assert.Equal(["shortest-path", "shortest-path-2", "spanning-tree"], Overlays(output).Select(o => o.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task Standard_input_is_read_once()
    {
        using var temp = new TempDirectory();

        var view = await Run(["view", "--input", "-", "--overlay", "-", "--no-open", "--output", temp.GetPath("v.html")], stdin: Routes);

        Assert.Equal(1, view.ExitCode);
        Assert.Contains("Standard input can be read once", view.Console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_payload_without_an_overlay_is_a_usage_error_listing_the_commands_that_have_one()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var rank = temp.WriteFile("rank.json", (await Run(["run", "pagerank", "--input", input, "--json"])).Console.OutputText);

        var view = await Run(["view", input, "--overlay", rank, "--no-open", "--json"]);

        Assert.Equal(1, view.ExitCode);
        var error = JsonDocument.Parse(view.Console.OutputText).RootElement.GetProperty("error");
        Assert.Equal("usage-error", error.GetProperty("code").GetString());
        Assert.Contains("'run pagerank' has no overlay", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Contains("run max-flow", error.GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Highlights_mark_vertices_and_edges_by_hand()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var output = temp.GetPath("v.html");

        var view = await Run(["view", "--input", input, "--highlight", "A->B,B->D", "--highlight", "F", "--no-open", "--output", output]);

        Assert.Equal(0, view.ExitCode);
        var overlays = Overlays(output);
        Assert.Equal(["highlight", "highlight-2"], overlays.Select(o => o.GetProperty("name").GetString()));
        Assert.Equal([0, 3], overlays[0].GetProperty("edges").EnumerateArray().Select(e => e.GetInt32()));
        Assert.Equal(3, overlays[0].GetProperty("vertices").GetArrayLength());
        Assert.Equal(1, overlays[1].GetProperty("vertices").GetArrayLength());
    }

    [Theory]
    [InlineData("Q", "'Q'")]
    [InlineData("B->A", "'B->A'")]
    public async Task An_unknown_highlight_is_a_usage_error_naming_it(string items, string named)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);

        var view = await Run(["view", "--input", input, "--highlight", items, "--no-open", "--output", temp.GetPath("v.html")]);

        Assert.Equal(1, view.ExitCode);
        Assert.Contains(named, view.Console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_with_view_writes_its_output_and_then_the_page()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var output = temp.GetPath("v.html");

        var text = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--verify", "--view", "--no-open", "--output", output]);

        Assert.Equal(0, text.ExitCode);
        Assert.Contains("path: A -> B -> D -> E -> F", text.Console.OutputText, StringComparison.Ordinal);
        Assert.EndsWith($"Wrote '{output}'.", text.Console.OutputText, StringComparison.Ordinal);
        Assert.Empty(text.Browser.Opened);
        var overlay = Assert.Single(Overlays(output));
        Assert.True(overlay.GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal(4, overlay.GetProperty("edges").GetArrayLength());

        var json = await Run(["run", "max-flow", "--input", input, "--source", "A", "--target", "F", "--capacity-key", "weight", "--view", "--no-open", "--output", output, "--json"]);

        Assert.Equal(0, json.ExitCode);
        Assert.Equal("run max-flow", JsonDocument.Parse(json.Console.OutputText).RootElement.GetProperty("command").GetString());
        Assert.Contains($"Wrote '{output}'.", json.Console.ErrorText, StringComparison.Ordinal);
        Assert.Equal("cut", Assert.Single(Overlays(output)).GetProperty("kind").GetString());
    }

    [Fact]
    public async Task Run_with_view_opens_the_page()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);

        var run = await Run(["run", "topological-sort", "--input", input, "--view"]);

        Assert.Equal(0, run.ExitCode);
        Assert.Equal([Path.ChangeExtension(input, ".html")], run.Browser.Opened);
    }

    [Fact]
    public async Task View_options_need_view_and_a_command_with_an_overlay()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);

        var noView = await Run(["run", "topological-sort", "--input", input, "--no-open"]);
        var unsupported = await Run(["run", "pagerank", "--input", input, "--view", "--no-open"]);
        var both = await Run(["run", "topological-sort", "--input", input, "--view", "--live", "--output", "x.html"]);

        Assert.Equal(1, noView.ExitCode);
        Assert.Contains("apply with --view only", noView.Console.ErrorText, StringComparison.Ordinal);
        Assert.Equal(1, unsupported.ExitCode);
        Assert.Contains("'run pagerank' has no overlay", unsupported.Console.ErrorText, StringComparison.Ordinal);
        Assert.Empty(unsupported.Console.OutputLines);
        Assert.Equal(1, both.ExitCode);
    }

    [Fact]
    public async Task Solve_with_view_opens_on_the_cycle_with_a_witnessed_badge()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("deps.dot", Cyclic);
        var output = temp.GetPath("v.html");

        var solve = await Run(["solve", "order", "--input", input, "--view", "--no-open", "--output", output]);

        Assert.Equal(0, solve.ExitCode);
        Assert.Contains($"Wrote '{output}'.", solve.Console.OutputText, StringComparison.Ordinal);
        var overlay = Assert.Single(Overlays(output));
        Assert.Equal("cycle", overlay.GetProperty("kind").GetString());
        Assert.Equal(2, overlay.GetProperty("edges").GetArrayLength());
        Assert.Equal("witnessed", overlay.GetProperty("verification").GetProperty("claim").GetString());
    }

    [Fact]
    public async Task Solve_with_view_and_json_keeps_one_payload_on_standard_output()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var output = temp.GetPath("v.html");

        var solve = await Run(["solve", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--view", "--no-open", "--output", output, "--json"]);

        Assert.Equal(0, solve.ExitCode);
        Assert.Equal("solve", JsonDocument.Parse(solve.Console.OutputText).RootElement.GetProperty("command").GetString());
        Assert.Contains($"Wrote '{output}'.", solve.Console.ErrorText, StringComparison.Ordinal);
        Assert.True(File.Exists(output));
    }

    [Fact]
    public async Task Solve_refuses_view_with_explain_only()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);

        var solve = await Run(["solve", "order", "--input", input, "--explain-only", "--view"]);

        Assert.Equal(1, solve.ExitCode);
        Assert.Contains("--explain-only", solve.Console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_with_live_view_serves_the_result_until_cancelled()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var console = new RecordingConsole();
        var browser = new SignallingBrowser();
        using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(1));

        var run = GraphCli.RunAsync(["run", "spanning-tree", "--input", input, "--view", "--live"], console, new FakeProcessRunner(), stop.Token, browser);
        var url = new Uri(await browser.Opened.WaitAsync(TimeSpan.FromSeconds(30)));
        using (var http = new HttpClient())
        {
            var data = GraphViewTests.Data(await http.GetStringAsync(url));
            Assert.True(data.GetProperty("routes").GetProperty("live").GetBoolean());
            Assert.Equal("spanning-tree", data.GetProperty("overlays")[0].GetProperty("name").GetString());
        }

        await stop.CancelAsync();
        Assert.Equal(0, await run.WaitAsync(TimeSpan.FromSeconds(30)));
    }

    [Theory]
    [MemberData(nameof(CliOverlayMappingTests.MappedCases), MemberType = typeof(CliOverlayMappingTests))]
    public async Task View_works_on_every_command_with_an_overlay(string name, string commandLine)
    {
        _ = name;
        using var temp = new TempDirectory();
        var output = temp.GetPath("v.html");

        var view = await Run([.. CliJsonSnapshotTests.Arguments(commandLine, temp), "--view", "--no-open", "--output", output]);

        Assert.Equal(0, view.ExitCode);
        Assert.Equal(commandLine.Split(' ')[1], Assert.Single(Overlays(output)).GetProperty("name").GetString());
    }

    [Fact]
    public async Task View_of_a_graph_read_from_standard_input_needs_an_output_before_the_command_runs()
    {
        var view = await Run(["run", "topological-sort", "--input", "-", "--view", "--no-open", "--json"], stdin: Cyclic);

        Assert.Equal(1, view.ExitCode);
        var root = JsonDocument.Parse(view.Console.OutputText).RootElement;
        Assert.Equal("usage-error", root.GetProperty("error").GetProperty("code").GetString());
        Assert.Contains("'--output'", root.GetProperty("error").GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_view_that_fails_after_the_command_keeps_standard_output_to_the_one_payload()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var output = temp.GetPath(Path.Combine("missing", "folder", "v.html"));
        Directory.CreateDirectory(output);

        var view = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--view", "--no-open", "--output", output, "--json"]);

        Assert.NotEqual(0, view.ExitCode);
        Assert.Equal("run shortest-path", JsonDocument.Parse(view.Console.OutputText).RootElement.GetProperty("command").GetString());
        Assert.NotEmpty(view.Console.ErrorText);
    }

    [Fact]
    public async Task A_path_on_an_undirected_graph_can_walk_an_edge_against_its_written_direction()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", "graph g { A -- B [weight=1]; C -- B [weight=1]; A -- C [weight=5]; B -- C [weight=9]; }");
        var output = temp.GetPath("v.html");

        var view = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "C", "--verify", "--view", "--no-open", "--output", output]);

        Assert.Equal(0, view.ExitCode);
        var overlay = Assert.Single(Overlays(output));
        Assert.Equal([0, 1], overlay.GetProperty("edges").EnumerateArray().Select(e => e.GetInt32()).Order());
        Assert.Equal(3, overlay.GetProperty("labelVertices").GetArrayLength());
        Assert.True(overlay.GetProperty("verification").GetProperty("valid").GetBoolean());
    }

    [Fact]
    public async Task View_draws_with_the_weights_the_command_used()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", "digraph g { A -> B [cost=2]; B -> C [cost=3]; A -> C [cost=9]; }");
        var output = temp.GetPath("v.html");

        var view = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "C", "--weight-key", "cost", "--view", "--no-open", "--output", output]);

        Assert.Equal(0, view.ExitCode);
        Assert.True(GraphViewTests.Data(File.ReadAllText(output)).GetProperty("weighted").GetBoolean());
    }

    private static async Task<(int ExitCode, RecordingConsole Console, RecordingBrowser Browser)> Run(string[] args, string? stdin = null)
    {
        var console = new RecordingConsole { Input = stdin is null ? TextReader.Null : new StringReader(stdin) };
        var browser = new RecordingBrowser();
        var exitCode = await GraphCli.RunAsync(args, console, new FakeProcessRunner(), browser: browser);
        return (exitCode, console, browser);
    }

    private static JsonElement[] Overlays(string page) =>
        [.. GraphViewTests.Data(File.ReadAllText(page)).GetProperty("overlays").EnumerateArray()];
}
