using System.CommandLine;
using System.Text.Json;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// JSON Graph Format and edge lists in the commands that read a graph, <c>--undirected</c> and <c>--vertices</c> for
/// edge lists, and <c>convert --to json|edge-list</c> with <c>--vertices-output</c>.
/// </summary>
public sealed class CliAdapterFormatTests
{
    private const string Roads = "source,target,km\nGhent,Bruges,50\nBruges,Ostend,28\nAntwerp,Mechelen,25\n";

    private const string Jgf = """
        {
          "graph": {
            "directed": true,
            "nodes": { "a": { "label": "Start" }, "b": {} },
            "edges": [ { "source": "a", "target": "b", "metadata": { "weight": 3 } } ]
          }
        }
        """;

    private const string Attributed = """
        digraph G {
          a [color=red];
          a -> b [weight=2];
          lonely;
        }
        """;

    [Test]
    public async Task Every_graph_reading_command_accepts_undirected_and_vertices()
    {
        var root = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());
        var readers = Leaves(root).Where(command => command.Options.Any(option => option.Name == "--input")).ToArray();

        await Assert.That(readers).IsNotEmpty();
        foreach (var command in readers)
        {
            await Assert.That(command.Options).Contains(option => option.Name == "--undirected");
            await Assert.That(command.Options).Contains(option => option.Name == "--vertices");
        }
        var isomorphism = Leaves(root).Single(command => command.Name == "isomorphism");
        await Assert.That(isomorphism.Options).Contains(option => option.Name == "--undirected");
        await Assert.That(isomorphism.Options).DoesNotContain(option => option.Name == "--vertices");
    }

    [Test]
    [Arguments("inspect --input FILE")]
    [Arguments("run topological-sort --input FILE")]
    [Arguments("run components --input FILE")]
    [Arguments("run pagerank --input FILE")]
    [Arguments("run cliques --input FILE")]
    [Arguments("run condensation --input FILE")]
    [Arguments("view --input FILE --output OUT --no-open")]
    [Arguments("render --input FILE --output OUT")]
    public async Task Graph_reading_commands_read_both_formats(string commandLine)
    {
        foreach (var (file, text) in new[] { ("roads.csv", Roads), ("g.json", Jgf) })
        {
            using var temp = new TempDirectory();
            var input = temp.WriteFile(file, text);
            var args = commandLine.Replace("FILE", input, StringComparison.Ordinal).Replace("OUT", temp.GetPath("out.txt"), StringComparison.Ordinal);

            var (exitCode, console) = await RunAsync(string.Empty, args + " --json");

            await Assert.That(exitCode == 0).IsTrue().Because($"{file}: {console.ErrorText}");
            using var _ = JsonDocument.Parse(console.OutputText);
        }
    }

    [Test]
    public async Task An_edge_list_is_directed_with_every_other_column_as_an_edge_attribute()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);

        var (exitCode, console) = await RunAsync(string.Empty, $"run shortest-path --input {input} --source Ghent --target Ostend --weight-key km --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("distance").GetDouble()).IsEqualTo(78d);
    }

    [Test]
    public async Task Undirected_reads_an_edge_list_as_undirected()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);

        var (exitCode, console) = await RunAsync(string.Empty, $"run components --input {input} --undirected --json");
        var (_, inspect) = await RunAsync(string.Empty, $"inspect --input {input} --undirected --json");

        using var components = JsonDocument.Parse(console.OutputText);
        using var summary = JsonDocument.Parse(inspect.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(components.RootElement.GetProperty("components").GetArrayLength()).IsEqualTo(2);
        await Assert.That(summary.RootElement.GetProperty("isDirected").GetBoolean()).IsFalse();
    }

    [Test]
    public async Task Vertices_adds_isolated_vertices_and_vertex_attributes()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);
        var vertices = temp.WriteFile("cities.csv", "id,h\nGhent,70\nBruges,25\nOstend,0\nAntwerp,5\nMechelen,9\nLeuven,30\n");

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} --vertices {vertices} --json");
        var (astarExit, astar) = await RunAsync(
            string.Empty,
            $"run shortest-path --input {input} --vertices {vertices} --source Ghent --target Ostend --weight-key km --algorithm astar --heuristic-key h --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(6);
        await Assert.That(astarExit).IsEqualTo(0);
        await Assert.That(astar.OutputText).Contains("\"reachable\": true");
    }

    [Test]
    public async Task Vertices_with_an_edge_to_an_unlisted_vertex_is_a_parse_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);
        var vertices = temp.WriteFile("cities.csv", "id\nGhent\n");

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} --vertices {vertices} --json");

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(console.OutputText).Contains("graph-parse-error");
    }

    [Test]
    public async Task A_missing_vertex_table_is_a_usage_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} --vertices {temp.GetPath("none.csv")}");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("none.csv");
    }

    [Test]
    [Arguments("--undirected")]
    [Arguments("--vertices VERTICES")]
    public async Task Edge_list_options_on_another_format_are_a_usage_error(string option)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);
        var vertices = temp.WriteFile("v.csv", "id\na\n");

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} {option.Replace("VERTICES", vertices, StringComparison.Ordinal)} --json");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.OutputText).Contains("usage-error");
        await Assert.That(console.ErrorText).Contains("edge list");
    }

    [Test]
    public async Task Isomorphism_applies_undirected_to_the_edge_list_input_only()
    {
        using var temp = new TempDirectory();
        var first = temp.WriteFile("first.csv", "source,target\nx,y\ny,z\n");
        var second = temp.WriteFile("second.dot", "graph { a -- b; b -- c; }");

        var (exitCode, console) = await RunAsync(string.Empty, $"run isomorphism {first} {second} --undirected --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("isIsomorphic").GetBoolean()).IsTrue();
    }

    [Test]
    public async Task Isomorphism_with_undirected_and_no_edge_list_is_a_usage_error()
    {
        using var temp = new TempDirectory();
        var first = temp.WriteFile("first.dot", "graph { a -- b; }");

        var (exitCode, console) = await RunAsync(string.Empty, $"run isomorphism {first} {first} --undirected");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("edge list");
    }

    [Test]
    public async Task Piped_json_graph_format_is_detected()
    {
        var (exitCode, console) = await RunAsync(Jgf, "inspect --input - --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("isDirected").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(2);
    }

    [Test]
    public async Task Piped_edge_list_honours_undirected()
    {
        var (exitCode, console) = await RunAsync(Roads, "inspect --input - --undirected --json");

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("isDirected").GetBoolean()).IsFalse();
    }

    [Test]
    [Arguments("json", Jgf)]
    [Arguments("edge-list", "source\ttarget\nx\ty\n")]
    public async Task Input_format_names_the_new_formats(string format, string text)
    {
        var (exitCode, console) = await RunAsync(text, $"inspect --input - --input-format {format} --json");

        await Assert.That(exitCode == 0).IsTrue();
    }

    [Test]
    public async Task Input_format_edge_list_on_a_dot_file_is_a_parse_error_on_line_1()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", "inspect --input - --input-format edge-list --json");

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(console.OutputText).Contains("\"line\": 1");
    }

    [Test]
    public async Task Convert_to_json_round_trips()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);

        var (exitCode, console) = await RunAsync(string.Empty, $"convert --input {input} --to json --json");

        using var document = JsonDocument.Parse(console.OutputText);
        var payload = document.RootElement;
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("format").GetString()).IsEqualTo("json");
        await Assert.That(payload.GetProperty("outputPath").GetString()).IsEqualTo(temp.GetPath("g.json"));
        var read = GraphReader.ReadFile(temp.GetPath("g.json"));
        await Assert.That(read.Vertices).IsEquivalentTo(["a", "b", "lonely"], CollectionOrdering.Matching);
        await Assert.That(read.VertexAttributes["a"]["color"]).IsEqualTo("red");
        await Assert.That(console.ErrorLines).IsEmpty();
    }

    [Test]
    public async Task Convert_to_edge_list_warns_when_vertex_attributes_or_isolated_vertices_are_lost()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);

        var (exitCode, console) = await RunAsync(string.Empty, $"convert --input {input} --to edge-list --json");

        using var document = JsonDocument.Parse(console.OutputText);
        var payload = document.RootElement;
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("format").GetString()).IsEqualTo("edge-list");
        await Assert.That(payload.GetProperty("outputPath").GetString()).IsEqualTo(temp.GetPath("g.csv"));
        await Assert.That(File.ReadAllText(temp.GetPath("g.csv"))).IsEqualTo("source,target,weight\na,b,2\n");
        var warning = await Assert.That(console.ErrorLines).HasSingleItem();
        await Assert.That(warning).Contains("--vertices-output");
        await Assert.That(warning).Contains("lonely");
    }

    [Test]
    public async Task Convert_to_edge_list_writes_the_vertex_table_that_reads_back()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);
        var vertices = temp.GetPath("vertices.csv");

        var (exitCode, console) = await RunAsync(string.Empty, $"convert --input {input} --to edge-list --vertices-output {vertices}");
        var (inspectExit, inspect) = await RunAsync(string.Empty, $"inspect --input {temp.GetPath("g.csv")} --vertices {vertices} --json");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();
        await Assert.That(File.ReadAllText(vertices)).IsEqualTo("id,color\na,red\nb,\nlonely,\n");
        using var document = JsonDocument.Parse(inspect.OutputText);
        await Assert.That(inspectExit).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(3);
    }

    [Test]
    public async Task Convert_to_edge_list_without_loss_writes_no_warning()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b [weight=1] }", "convert --input - --to edge-list");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).IsEqualTo("source,target,weight\na,b,1");
        await Assert.That(console.ErrorLines).IsEmpty();
    }

    [Test]
    public async Task Vertices_output_with_another_target_format_is_a_usage_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);

        var (exitCode, console) = await RunAsync(string.Empty, $"convert --input {input} --to gml --vertices-output {temp.GetPath("v.csv")}");

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("--to edge-list");
    }

    private static async Task<(int ExitCode, RecordingConsole Console)> RunAsync(string standardInput, string commandLine)
    {
        var console = new RecordingConsole { Input = new StringReader(standardInput) };
        var exitCode = await GraphCli.RunAsync(commandLine.Split(' '), console, new FakeProcessRunner(), browser: new RecordingBrowser());
        return (exitCode, console);
    }

    private static IEnumerable<Command> Leaves(Command command) =>
        command.Subcommands.Count == 0 ? [command] : command.Subcommands.SelectMany(Leaves);
}
