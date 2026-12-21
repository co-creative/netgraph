using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>How the command line reads its words: response files, flags, repeated options and <c>--</c>.</summary>
public sealed class CliParsingTests
{
    private const string RouteMap = """
        digraph RouteMap {
          A [h=6]; B [h=4]; C [h=4]; D [h=2]; E [h=1]; F [h=0];
          A -> B [weight=2];
          A -> C [weight=6];
          B -> C [weight=2];
          B -> D [weight=2];
          C -> D [weight=2];
          C -> E [weight=4];
          D -> E [weight=1];
          D -> F [weight=7];
          E -> F [weight=1];
        }
        """;

    [Test]
    public async Task Existing_invocation_prints_what_1_0_0_printed()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("route-map.dot", RouteMap);

        var (exitCode, console) = await RunAsync("run", "shortest-path", "--input", input, "--source", "A", "--target", "F", "--algorithm", "astar", "--heuristic-key", "h");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).IsEquivalentTo(["algorithm: astar", "inputDirected: true", "source: A", "target: F", "reachable: true", "distance: 6", "path: A -> B -> D -> E -> F"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Response_file_runs_the_same_command_as_typed_in_full()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("deps.dot", RouteMap);
        var responseFile = temp.WriteFile("args.rsp", $"run topological-sort --input \"{input}\" --json");

        var (typedExitCode, typed) = await RunAsync("run", "topological-sort", "--input", input, "--json");
        var (fileExitCode, fromFile) = await RunAsync("@" + responseFile);

        await Assert.That(typedExitCode).IsEqualTo(0);
        await Assert.That(fileExitCode).IsEqualTo(0);
        await Assert.That(fromFile.OutputLines).IsEquivalentTo(typed.OutputLines, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Value_starting_with_an_at_sign_is_kept_when_no_such_file_exists()
    {
        var (exitCode, console) = await RunAsync("generate", "path", "--vertices", "2", "--graph-name", "@G");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("@G");
    }

    [Test]
    [Arguments("--reverse", "reverse: true")]
    [Arguments("--reverse=true", "reverse: true")]
    [Arguments("--reverse=false", "reverse: false")]
    [Arguments("--reverse false", "reverse: false")]
    [Arguments("", "reverse: false")]
    public async Task Flags_are_set_alone_or_with_a_value(string flag, string expected)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", RouteMap);

        var (exitCode, console) = await RunAsync(["run", "traversal", "--input", input, "--start", "F", .. flag.Split(' ', StringSplitOptions.RemoveEmptyEntries)]);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).Contains(expected);
    }

    [Test]
    public async Task Repeated_option_keeps_the_last_value()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", RouteMap);

        var (exitCode, console) = await RunAsync("run", "shortest-path", "--input", "missing.dot", "--input", input, "--source", "A", "--target", "F", "--algorithm", "dijkstra", "--algorithm", "bellman-ford");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).Contains("algorithm: bellman-ford");
    }

    [Test]
    public async Task Repeated_flag_is_still_set()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", RouteMap);

        var (exitCode, console) = await RunAsync("run", "traversal", "--input", input, "--start", "F", "--reverse", "--reverse");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).Contains("reverse: true");
    }

    [Test]
    public async Task Words_after_a_double_dash_are_arguments()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", RouteMap);

        var (exitCode, console) = await RunAsync("run", "isomorphism", "--json", "--", input, input);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("\"isIsomorphic\": true");
    }

    [Test]
    public async Task Option_after_a_double_dash_is_not_an_option()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", RouteMap);

        var (exitCode, console) = await RunAsync("run", "topological-sort", "--json", "--", "--input", input);

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("--input");
    }

    [Test]
    public async Task Extra_word_is_an_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", RouteMap);

        var (exitCode, console) = await RunAsync("run", "topological-sort", "--input", input, "extra");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("'extra'");
        foreach (var line in console.OutputLines)
        {
            await Assert.That(string.IsNullOrWhiteSpace(line)).IsTrue();
        }
    }

    [Test]
    public async Task Numbers_are_read_with_a_dot_and_invalid_numbers_are_usage_errors()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", RouteMap);

        var (validExitCode, _) = await RunAsync("run", "pagerank", "--input", input, "--damping", "0.5");
        var (invalidExitCode, invalid) = await RunAsync("run", "pagerank", "--input", input, "--damping", "half");

        await Assert.That(validExitCode).IsEqualTo(0);
        await Assert.That(invalidExitCode).IsEqualTo(1);
        await Assert.That(invalid.ErrorText).Contains("'half'");
    }

    private static async Task<(int ExitCode, RecordingConsole Console)> RunAsync(params string[] args)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(args, console, new FakeProcessRunner(), browser: new RecordingBrowser());
        return (exitCode, console);
    }
}
