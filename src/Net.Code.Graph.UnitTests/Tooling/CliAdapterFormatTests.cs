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

    [Fact]
    public void Every_graph_reading_command_accepts_undirected_and_vertices()
    {
        var root = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());
        var readers = Leaves(root).Where(command => command.Options.Any(option => option.Name == "--input")).ToArray();

        Assert.NotEmpty(readers);
        Assert.All(readers, command =>
        {
            Assert.Contains(command.Options, option => option.Name == "--undirected");
            Assert.Contains(command.Options, option => option.Name == "--vertices");
        });
        var isomorphism = Leaves(root).Single(command => command.Name == "isomorphism");
        Assert.Contains(isomorphism.Options, option => option.Name == "--undirected");
        Assert.DoesNotContain(isomorphism.Options, option => option.Name == "--vertices");
    }

    [Theory]
    [InlineData("inspect --input FILE")]
    [InlineData("run topological-sort --input FILE")]
    [InlineData("run components --input FILE")]
    [InlineData("run pagerank --input FILE")]
    [InlineData("run cliques --input FILE")]
    [InlineData("run condensation --input FILE")]
    [InlineData("view --input FILE --output OUT --no-open")]
    [InlineData("render --input FILE --output OUT")]
    public async Task Graph_reading_commands_read_both_formats(string commandLine)
    {
        foreach (var (file, text) in new[] { ("roads.csv", Roads), ("g.json", Jgf) })
        {
            using var temp = new TempDirectory();
            var input = temp.WriteFile(file, text);
            var args = commandLine.Replace("FILE", input, StringComparison.Ordinal).Replace("OUT", temp.GetPath("out.txt"), StringComparison.Ordinal);

            var (exitCode, console) = await RunAsync(string.Empty, args + " --json");

            Assert.True(exitCode == 0, $"{file}: {console.ErrorText}");
            using var _ = JsonDocument.Parse(console.OutputText);
        }
    }

    [Fact]
    public async Task An_edge_list_is_directed_with_every_other_column_as_an_edge_attribute()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);

        var (exitCode, console) = await RunAsync(string.Empty, $"run shortest-path --input {input} --source Ghent --target Ostend --weight-key km --json");

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal(78d, document.RootElement.GetProperty("distance").GetDouble());
    }

    [Fact]
    public async Task Undirected_reads_an_edge_list_as_undirected()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);

        var (exitCode, console) = await RunAsync(string.Empty, $"run components --input {input} --undirected --json");
        var (_, inspect) = await RunAsync(string.Empty, $"inspect --input {input} --undirected --json");

        using var components = JsonDocument.Parse(console.OutputText);
        using var summary = JsonDocument.Parse(inspect.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal(2, components.RootElement.GetProperty("components").GetArrayLength());
        Assert.False(summary.RootElement.GetProperty("isDirected").GetBoolean());
    }

    [Fact]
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
        Assert.Equal(0, exitCode);
        Assert.Equal(6, document.RootElement.GetProperty("vertexCount").GetInt32());
        Assert.Equal(0, astarExit);
        Assert.Contains("\"reachable\": true", astar.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Vertices_with_an_edge_to_an_unlisted_vertex_is_a_parse_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);
        var vertices = temp.WriteFile("cities.csv", "id\nGhent\n");

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} --vertices {vertices} --json");

        Assert.Equal(3, exitCode);
        Assert.Contains("graph-parse-error", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_missing_vertex_table_is_a_usage_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("roads.csv", Roads);

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} --vertices {temp.GetPath("none.csv")}");

        Assert.Equal(1, exitCode);
        Assert.Contains("none.csv", console.ErrorText, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--undirected")]
    [InlineData("--vertices VERTICES")]
    public async Task Edge_list_options_on_another_format_are_a_usage_error(string option)
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);
        var vertices = temp.WriteFile("v.csv", "id\na\n");

        var (exitCode, console) = await RunAsync(string.Empty, $"inspect --input {input} {option.Replace("VERTICES", vertices, StringComparison.Ordinal)} --json");

        Assert.Equal(1, exitCode);
        Assert.Contains("usage-error", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("edge list", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Isomorphism_applies_undirected_to_the_edge_list_input_only()
    {
        using var temp = new TempDirectory();
        var first = temp.WriteFile("first.csv", "source,target\nx,y\ny,z\n");
        var second = temp.WriteFile("second.dot", "graph { a -- b; b -- c; }");

        var (exitCode, console) = await RunAsync(string.Empty, $"run isomorphism {first} {second} --undirected --json");

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.True(document.RootElement.GetProperty("isIsomorphic").GetBoolean());
    }

    [Fact]
    public async Task Isomorphism_with_undirected_and_no_edge_list_is_a_usage_error()
    {
        using var temp = new TempDirectory();
        var first = temp.WriteFile("first.dot", "graph { a -- b; }");

        var (exitCode, console) = await RunAsync(string.Empty, $"run isomorphism {first} {first} --undirected");

        Assert.Equal(1, exitCode);
        Assert.Contains("edge list", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Piped_json_graph_format_is_detected()
    {
        var (exitCode, console) = await RunAsync(Jgf, "inspect --input - --json");

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.True(document.RootElement.GetProperty("isDirected").GetBoolean());
        Assert.Equal(2, document.RootElement.GetProperty("vertexCount").GetInt32());
    }

    [Fact]
    public async Task Piped_edge_list_honours_undirected()
    {
        var (exitCode, console) = await RunAsync(Roads, "inspect --input - --undirected --json");

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(0, exitCode);
        Assert.False(document.RootElement.GetProperty("isDirected").GetBoolean());
    }

    [Theory]
    [InlineData("json", Jgf)]
    [InlineData("edge-list", "source\ttarget\nx\ty\n")]
    public async Task Input_format_names_the_new_formats(string format, string text)
    {
        var (exitCode, console) = await RunAsync(text, $"inspect --input - --input-format {format} --json");

        Assert.True(exitCode == 0, console.ErrorText);
    }

    [Fact]
    public async Task Input_format_edge_list_on_a_dot_file_is_a_parse_error_on_line_1()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b }", "inspect --input - --input-format edge-list --json");

        Assert.Equal(3, exitCode);
        Assert.Contains("\"line\": 1", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_to_json_round_trips()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);

        var (exitCode, console) = await RunAsync(string.Empty, $"convert --input {input} --to json --json");

        using var document = JsonDocument.Parse(console.OutputText);
        var payload = document.RootElement;
        Assert.Equal(0, exitCode);
        Assert.Equal("json", payload.GetProperty("format").GetString());
        Assert.Equal(temp.GetPath("g.json"), payload.GetProperty("outputPath").GetString());
        var read = GraphReader.ReadFile(temp.GetPath("g.json"));
        Assert.Equal(["a", "b", "lonely"], read.Vertices);
        Assert.Equal("red", read.VertexAttributes["a"]["color"]);
        Assert.Empty(console.ErrorLines);
    }

    [Fact]
    public async Task Convert_to_edge_list_warns_when_vertex_attributes_or_isolated_vertices_are_lost()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);

        var (exitCode, console) = await RunAsync(string.Empty, $"convert --input {input} --to edge-list --json");

        using var document = JsonDocument.Parse(console.OutputText);
        var payload = document.RootElement;
        Assert.Equal(0, exitCode);
        Assert.Equal("edge-list", payload.GetProperty("format").GetString());
        Assert.Equal(temp.GetPath("g.csv"), payload.GetProperty("outputPath").GetString());
        Assert.Equal("source,target,weight\na,b,2\n", File.ReadAllText(temp.GetPath("g.csv")));
        var warning = Assert.Single(console.ErrorLines);
        Assert.Contains("--vertices-output", warning, StringComparison.Ordinal);
        Assert.Contains("lonely", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_to_edge_list_writes_the_vertex_table_that_reads_back()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);
        var vertices = temp.GetPath("vertices.csv");

        var (exitCode, console) = await RunAsync(string.Empty, $"convert --input {input} --to edge-list --vertices-output {vertices}");
        var (inspectExit, inspect) = await RunAsync(string.Empty, $"inspect --input {temp.GetPath("g.csv")} --vertices {vertices} --json");

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);
        Assert.Equal("id,color\na,red\nb,\nlonely,\n", File.ReadAllText(vertices));
        using var document = JsonDocument.Parse(inspect.OutputText);
        Assert.Equal(0, inspectExit);
        Assert.Equal(3, document.RootElement.GetProperty("vertexCount").GetInt32());
    }

    [Fact]
    public async Task Convert_to_edge_list_without_loss_writes_no_warning()
    {
        var (exitCode, console) = await RunAsync("digraph { a -> b [weight=1] }", "convert --input - --to edge-list");

        Assert.Equal(0, exitCode);
        Assert.Equal("source,target,weight\na,b,1", console.OutputText);
        Assert.Empty(console.ErrorLines);
    }

    [Fact]
    public async Task Vertices_output_with_another_target_format_is_a_usage_error()
    {
        using var temp = new TempDirectory();
        var input = temp.WriteFile("g.dot", Attributed);

        var (exitCode, console) = await RunAsync(string.Empty, $"convert --input {input} --to gml --vertices-output {temp.GetPath("v.csv")}");

        Assert.Equal(1, exitCode);
        Assert.Contains("--to edge-list", console.ErrorText, StringComparison.Ordinal);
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
