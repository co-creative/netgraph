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

    [Test]
    public async Task A_piped_result_becomes_an_overlay_with_its_verdict()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var run = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--verify", "--json"]);
        var output = temp.GetPath("v.html");

        var view = await Run(["view", "--input", input, "--overlay", "-", "--no-open", "--output", output], stdin: run.Console.OutputText);

        await Assert.That(view.ExitCode).IsEqualTo(0);
        var overlay = await Assert.That(Overlays(output)).HasSingleItem();
        await Assert.That(overlay.GetProperty("name").GetString()).IsEqualTo("shortest-path");
        await Assert.That(overlay.GetProperty("kind").GetString()).IsEqualTo("path");
        await Assert.That(overlay.GetProperty("vertices").GetArrayLength()).IsEqualTo(5);
        await Assert.That(overlay.GetProperty("verification").GetProperty("valid").GetBoolean()).IsTrue();
        await Assert.That(overlay.GetProperty("verification").GetProperty("claim").GetString()).IsEqualTo("optimal");
    }

    [Test]
    public async Task Overlay_files_can_be_repeated_and_names_stay_unique()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var path = temp.WriteFile("path.json", (await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--json"])).Console.OutputText);
        var other = temp.WriteFile("other.json", (await Run(["run", "shortest-path", "--input", input, "--source", "B", "--target", "E", "--json"])).Console.OutputText);
        var tree = temp.WriteFile("tree.json", (await Run(["run", "spanning-tree", "--input", input, "--json"])).Console.OutputText);
        var output = temp.GetPath("v.html");

        var view = await Run(["view", input, "--overlay", path, "--overlay", other, "--overlay", tree, "--no-open", "--output", output]);

        await Assert.That(view.ExitCode).IsEqualTo(0);
        await Assert.That(Overlays(output).Select(o => o.GetProperty("name").GetString()!)).IsEquivalentTo(["shortest-path", "shortest-path-2", "spanning-tree"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Standard_input_is_read_once()
    {
        using var temp = new TempDirectory();

        var view = await Run(["view", "--input", "-", "--overlay", "-", "--no-open", "--output", temp.GetPath("v.html")], stdin: Routes);

        await Assert.That(view.ExitCode).IsEqualTo(1);
        await Assert.That(view.Console.ErrorText).Contains("Standard input can be read once");
    }

    [Test]
    public async Task A_payload_without_an_overlay_is_a_usage_error_listing_the_commands_that_have_one()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var rank = temp.WriteFile("rank.json", (await Run(["run", "pagerank", "--input", input, "--json"])).Console.OutputText);

        var view = await Run(["view", input, "--overlay", rank, "--no-open", "--json"]);

        await Assert.That(view.ExitCode).IsEqualTo(1);
        var error = JsonDocument.Parse(view.Console.OutputText).RootElement.GetProperty("error");
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("usage-error");
        await Assert.That(error.GetProperty("message").GetString()).Contains("'run pagerank' has no overlay");
        await Assert.That(error.GetProperty("message").GetString()).Contains("run max-flow");
    }

    [Test]
    public async Task Highlights_mark_vertices_and_edges_by_hand()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var output = temp.GetPath("v.html");

        var view = await Run(["view", "--input", input, "--highlight", "A->B,B->D", "--highlight", "F", "--no-open", "--output", output]);

        await Assert.That(view.ExitCode).IsEqualTo(0);
        var overlays = Overlays(output);
        await Assert.That(overlays.Select(o => o.GetProperty("name").GetString()!)).IsEquivalentTo(["highlight", "highlight-2"], CollectionOrdering.Matching);
        await Assert.That(overlays[0].GetProperty("edges").EnumerateArray().Select(e => e.GetInt32())).IsEquivalentTo([0, 3], CollectionOrdering.Matching);
        await Assert.That(overlays[0].GetProperty("vertices").GetArrayLength()).IsEqualTo(3);
        await Assert.That(overlays[1].GetProperty("vertices").GetArrayLength()).IsEqualTo(1);
    }

    [Test]
    [Arguments("Q", "'Q'")]
    [Arguments("B->A", "'B->A'")]
    public async Task An_unknown_highlight_is_a_usage_error_naming_it(string items, string named)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);

        var view = await Run(["view", "--input", input, "--highlight", items, "--no-open", "--output", temp.GetPath("v.html")]);

        await Assert.That(view.ExitCode).IsEqualTo(1);
        await Assert.That(view.Console.ErrorText).Contains(named);
    }

    [Test]
    public async Task Run_with_view_writes_its_output_and_then_the_page()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var output = temp.GetPath("v.html");

        var text = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--verify", "--view", "--no-open", "--output", output]);

        await Assert.That(text.ExitCode).IsEqualTo(0);
        await Assert.That(text.Console.OutputText).Contains("path: A -> B -> D -> E -> F");
        await Assert.That(text.Console.OutputText).EndsWith($"Wrote '{output}'.");
        await Assert.That(text.Browser.Opened).IsEmpty();
        var overlay = await Assert.That(Overlays(output)).HasSingleItem();
        await Assert.That(overlay.GetProperty("verification").GetProperty("valid").GetBoolean()).IsTrue();
        await Assert.That(overlay.GetProperty("edges").GetArrayLength()).IsEqualTo(4);

        var json = await Run(["run", "max-flow", "--input", input, "--source", "A", "--target", "F", "--capacity-key", "weight", "--view", "--no-open", "--output", output, "--json"]);

        await Assert.That(json.ExitCode).IsEqualTo(0);
        await Assert.That(JsonDocument.Parse(json.Console.OutputText).RootElement.GetProperty("command").GetString()).IsEqualTo("run max-flow");
        await Assert.That(json.Console.ErrorText).Contains($"Wrote '{output}'.");
        await Assert.That((await Assert.That(Overlays(output)).HasSingleItem()).GetProperty("kind").GetString()).IsEqualTo("cut");
    }

    [Test]
    public async Task Run_with_view_opens_the_page()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);

        var run = await Run(["run", "topological-sort", "--input", input, "--view"]);

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Browser.Opened).IsEquivalentTo([Path.ChangeExtension(input, ".html")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task View_options_need_view_and_a_command_with_an_overlay()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);

        var noView = await Run(["run", "topological-sort", "--input", input, "--no-open"]);
        var unsupported = await Run(["run", "pagerank", "--input", input, "--view", "--no-open"]);
        var both = await Run(["run", "topological-sort", "--input", input, "--view", "--live", "--output", "x.html"]);

        await Assert.That(noView.ExitCode).IsEqualTo(1);
        await Assert.That(noView.Console.ErrorText).Contains("apply with --view only");
        await Assert.That(unsupported.ExitCode).IsEqualTo(1);
        await Assert.That(unsupported.Console.ErrorText).Contains("'run pagerank' has no overlay");
        await Assert.That(unsupported.Console.OutputLines).IsEmpty();
        await Assert.That(both.ExitCode).IsEqualTo(1);
    }

    [Test]
    public async Task Solve_with_view_opens_on_the_cycle_with_a_witnessed_badge()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("deps.dot", Cyclic);
        var output = temp.GetPath("v.html");

        var solve = await Run(["solve", "order", "--input", input, "--view", "--no-open", "--output", output]);

        await Assert.That(solve.ExitCode).IsEqualTo(0);
        await Assert.That(solve.Console.OutputText).Contains($"Wrote '{output}'.");
        var overlay = await Assert.That(Overlays(output)).HasSingleItem();
        await Assert.That(overlay.GetProperty("kind").GetString()).IsEqualTo("cycle");
        await Assert.That(overlay.GetProperty("edges").GetArrayLength()).IsEqualTo(2);
        await Assert.That(overlay.GetProperty("verification").GetProperty("claim").GetString()).IsEqualTo("witnessed");
    }

    [Test]
    public async Task Solve_with_view_and_json_keeps_one_payload_on_standard_output()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var output = temp.GetPath("v.html");

        var solve = await Run(["solve", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--view", "--no-open", "--output", output, "--json"]);

        await Assert.That(solve.ExitCode).IsEqualTo(0);
        await Assert.That(JsonDocument.Parse(solve.Console.OutputText).RootElement.GetProperty("command").GetString()).IsEqualTo("solve");
        await Assert.That(solve.Console.ErrorText).Contains($"Wrote '{output}'.");
        await Assert.That(File.Exists(output)).IsTrue();
    }

    [Test]
    public async Task Solve_refuses_view_with_explain_only()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);

        var solve = await Run(["solve", "order", "--input", input, "--explain-only", "--view"]);

        await Assert.That(solve.ExitCode).IsEqualTo(1);
        await Assert.That(solve.Console.ErrorText).Contains("--explain-only");
    }

    [Test]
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
            await Assert.That(data.GetProperty("routes").GetProperty("live").GetBoolean()).IsTrue();
            await Assert.That(data.GetProperty("overlays")[0].GetProperty("name").GetString()).IsEqualTo("spanning-tree");
        }

        await stop.CancelAsync();
        await Assert.That(await run.WaitAsync(TimeSpan.FromSeconds(30))).IsEqualTo(0);
    }

    [Test]
    [MethodDataSource(typeof(CliOverlayMappingTests), nameof(CliOverlayMappingTests.MappedCases))]
    public async Task View_works_on_every_command_with_an_overlay(string name, string commandLine)
    {
        _ = name;
        using var temp = new TempDirectory();
        var output = temp.GetPath("v.html");

        var view = await Run([.. CliJsonSnapshotTests.Arguments(commandLine, temp), "--view", "--no-open", "--output", output]);

        await Assert.That(view.ExitCode).IsEqualTo(0);
        await Assert.That((await Assert.That(Overlays(output)).HasSingleItem()).GetProperty("name").GetString()).IsEqualTo(commandLine.Split(' ')[1]);
    }

    [Test]
    public async Task View_of_a_graph_read_from_standard_input_needs_an_output_before_the_command_runs()
    {
        var view = await Run(["run", "topological-sort", "--input", "-", "--view", "--no-open", "--json"], stdin: Cyclic);

        await Assert.That(view.ExitCode).IsEqualTo(1);
        var root = JsonDocument.Parse(view.Console.OutputText).RootElement;
        await Assert.That(root.GetProperty("error").GetProperty("code").GetString()).IsEqualTo("usage-error");
        await Assert.That(root.GetProperty("error").GetProperty("message").GetString()).Contains("'--output'");
    }

    [Test]
    public async Task A_view_that_fails_after_the_command_keeps_standard_output_to_the_one_payload()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Routes);
        var output = temp.GetPath(Path.Combine("missing", "folder", "v.html"));
        Directory.CreateDirectory(output);

        var view = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--view", "--no-open", "--output", output, "--json"]);

        await Assert.That(view.ExitCode).IsNotEqualTo(0);
        await Assert.That(JsonDocument.Parse(view.Console.OutputText).RootElement.GetProperty("command").GetString()).IsEqualTo("run shortest-path");
        await Assert.That(view.Console.ErrorText).IsNotEmpty();
    }

    [Test]
    public async Task A_path_on_an_undirected_graph_can_walk_an_edge_against_its_written_direction()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", "graph g { A -- B [weight=1]; C -- B [weight=1]; A -- C [weight=5]; B -- C [weight=9]; }");
        var output = temp.GetPath("v.html");

        var view = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "C", "--verify", "--view", "--no-open", "--output", output]);

        await Assert.That(view.ExitCode).IsEqualTo(0);
        var overlay = await Assert.That(Overlays(output)).HasSingleItem();
        await Assert.That(overlay.GetProperty("edges").EnumerateArray().Select(e => e.GetInt32()).Order()).IsEquivalentTo([0, 1], CollectionOrdering.Matching);
        await Assert.That(overlay.GetProperty("labelVertices").GetArrayLength()).IsEqualTo(3);
        await Assert.That(overlay.GetProperty("verification").GetProperty("valid").GetBoolean()).IsTrue();
    }

    [Test]
    public async Task View_draws_with_the_weights_the_command_used()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", "digraph g { A -> B [cost=2]; B -> C [cost=3]; A -> C [cost=9]; }");
        var output = temp.GetPath("v.html");

        var view = await Run(["run", "shortest-path", "--input", input, "--source", "A", "--target", "C", "--weight-key", "cost", "--view", "--no-open", "--output", output]);

        await Assert.That(view.ExitCode).IsEqualTo(0);
        await Assert.That(GraphViewTests.Data(File.ReadAllText(output)).GetProperty("weighted").GetBoolean()).IsTrue();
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
