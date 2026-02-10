using System.Text.Json;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed class GraphCliTests
{
    [Fact]
    public async Task Inspect_json_outputs_graph_summary()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["inspect", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("isDirected").GetBoolean());
        Assert.Equal(3, document.RootElement.GetProperty("vertexCount").GetInt32());
        Assert.Equal(3, document.RootElement.GetProperty("edgeCount").GetInt32());
    }

    [Fact]
    public async Task Inspect_json_outputs_graph_summary_for_dot_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["inspect", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("isDirected").GetBoolean());
        Assert.Equal(3, document.RootElement.GetProperty("vertexCount").GetInt32());
        Assert.Equal(3, document.RootElement.GetProperty("edgeCount").GetInt32());
    }

    [Fact]
    public async Task Inspect_json_outputs_graph_summary_for_gml_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.gml", DirectedWeightedGml);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["inspect", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("isDirected").GetBoolean());
        Assert.Equal(3, document.RootElement.GetProperty("vertexCount").GetInt32());
        Assert.Equal(3, document.RootElement.GetProperty("edgeCount").GetInt32());
    }

    [Fact]
    public async Task Render_dot_writes_output_file()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var outputPath = temp.GetPath("graph.dot");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["render", "--input", inputPath, "--format", "dot", "--output", outputPath],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(outputPath));
        var dot = File.ReadAllText(outputPath);
        Assert.Contains("digraph \"G\" {", dot, StringComparison.Ordinal);
        Assert.Contains("\"A\" -> \"B\";", dot, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Render_svg_invokes_graphviz_process_runner()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var outputPath = temp.GetPath("graph.svg");
        var console = new RecordingConsole();
        var processRunner = new FakeProcessRunner
        {
            OnRunAsync = (fileName, arguments, _) =>
            {
                var outputIndex = arguments.ToList().IndexOf("-o");
                var outputFile = arguments[outputIndex + 1];
                File.WriteAllText(outputFile, "<svg />");
                return Task.FromResult(new ProcessRunResult(0, string.Empty, string.Empty));
            }
        };

        var exitCode = await GraphCli.RunAsync(
            ["render", "--input", inputPath, "--format", "svg", "--output", outputPath],
            console,
            processRunner);

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(outputPath));
        Assert.Single(processRunner.Invocations);
        Assert.Equal("dot", processRunner.Invocations[0].FileName);
        Assert.Contains("-Tsvg", processRunner.Invocations[0].Arguments);
    }

    [Fact]
    public async Task Render_svg_returns_dependency_missing_when_dot_is_unavailable()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var console = new RecordingConsole();
        var processRunner = new FakeProcessRunner
        {
            OnRunAsync = (_, _, _) => throw new FileNotFoundException("dot")
        };

        var exitCode = await GraphCli.RunAsync(
            ["render", "--input", inputPath, "--format", "svg"],
            console,
            processRunner);

        Assert.Equal(5, exitCode);
        Assert.Contains("Graphviz 'dot' executable was not found", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_graphml_to_dot_writes_output_file()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var outputPath = temp.GetPath("converted.dot");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["convert", "--input", inputPath, "--to", "dot", "--output", outputPath],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(outputPath));
        Assert.Contains("digraph", File.ReadAllText(outputPath), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_shortest_path_dijkstra_outputs_deterministic_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            [
                "run",
                "shortest-path",
                "--input",
                inputPath,
                "--source",
                "A",
                "--target",
                "C",
                "--algorithm",
                "dijkstra",
                "--weight-key",
                "weight",
                "--json"
            ],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);

        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal("dijkstra", document.RootElement.GetProperty("algorithm").GetString());
        Assert.True(document.RootElement.GetProperty("reachable").GetBoolean());
        Assert.Equal(3d, document.RootElement.GetProperty("distance").GetDouble());

        var path = document.RootElement.GetProperty("path").EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.Equal(["A", "B", "C"], path);
    }

    [Fact]
    public async Task Run_shortest_path_returns_algorithm_error_for_missing_weight_key()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedUnweightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "shortest-path", "--input", inputPath, "--source", "A", "--target", "C"],
            console,
            new FakeProcessRunner());

        Assert.Equal(4, exitCode);
        Assert.Contains("missing required weight key 'weight'", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_shortest_path_supports_undirected_input_by_projection()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", UndirectedWeightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            [
                "run",
                "shortest-path",
                "--input",
                inputPath,
                "--source",
                "A",
                "--target",
                "C",
                "--algorithm",
                "dijkstra",
                "--weight-key",
                "weight",
                "--json"
            ],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("reachable").GetBoolean());
        Assert.Equal(5d, document.RootElement.GetProperty("distance").GetDouble());
    }

    [Fact]
    public async Task Run_shortest_path_supports_dot_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "shortest-path", "--input", inputPath, "--source", "A", "--target", "C", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("reachable").GetBoolean());
        Assert.Equal(3d, document.RootElement.GetProperty("distance").GetDouble());
    }

    [Fact]
    public async Task Run_shortest_path_supports_gml_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.gml", DirectedWeightedGml);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "shortest-path", "--input", inputPath, "--source", "A", "--target", "C", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("reachable").GetBoolean());
        Assert.Equal(3d, document.RootElement.GetProperty("distance").GetDouble());
    }

    [Fact]
    public async Task Unknown_command_returns_usage_error()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["does-not-exist"],
            console,
            new FakeProcessRunner());

        Assert.Equal(1, exitCode);
        Assert.Contains("Unknown command", console.ErrorText, StringComparison.Ordinal);
    }

    private const string DirectedWeightedGraphMl = """
        <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
          <key id="weight" for="edge" attr.name="weight" attr.type="double" />
          <graph edgedefault="directed">
            <node id="A" />
            <node id="B" />
            <node id="C" />
            <edge source="A" target="B">
              <data key="weight">1</data>
            </edge>
            <edge source="B" target="C">
              <data key="weight">2</data>
            </edge>
            <edge source="A" target="C">
              <data key="weight">10</data>
            </edge>
          </graph>
        </graphml>
        """;

    private const string DirectedUnweightedGraphMl = """
        <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
          <graph edgedefault="directed">
            <node id="A" />
            <node id="B" />
            <node id="C" />
            <edge source="A" target="B" />
            <edge source="B" target="C" />
          </graph>
        </graphml>
        """;

    private const string UndirectedWeightedGraphMl = """
        <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
          <key id="weight" for="edge" attr.name="weight" attr.type="double" />
          <graph edgedefault="undirected">
            <node id="A" />
            <node id="B" />
            <node id="C" />
            <edge source="A" target="B">
              <data key="weight">2</data>
            </edge>
            <edge source="B" target="C">
              <data key="weight">3</data>
            </edge>
          </graph>
        </graphml>
        """;

    private const string DirectedWeightedDot = """
        digraph "G" {
          A -> B [weight=1];
          B -> C [weight=2];
          A -> C [weight=10];
        }
        """;

    private const string DirectedWeightedGml = """
        graph [
          directed 1
          node [ id "A" ]
          node [ id "B" ]
          node [ id "C" ]
          edge [ source "A" target "B" weight 1 ]
          edge [ source "B" target "C" weight 2 ]
          edge [ source "A" target "C" weight 10 ]
        ]
        """;

    private sealed class RecordingConsole : IGraphToolConsole
    {
        public List<string> OutputLines { get; } = [];

        public List<string> ErrorLines { get; } = [];

        public string OutputText => string.Join(Environment.NewLine, OutputLines);

        public string ErrorText => string.Join(Environment.NewLine, ErrorLines);

        public void WriteLine(string message) => OutputLines.Add(message);

        public void WriteErrorLine(string message) => ErrorLines.Add(message);
    }

    private sealed class FakeProcessRunner : IProcessRunner
    {
        public List<Invocation> Invocations { get; } = [];

        public Func<string, IReadOnlyList<string>, CancellationToken, Task<ProcessRunResult>> OnRunAsync { get; set; } =
            static (_, _, _) => Task.FromResult(new ProcessRunResult(0, string.Empty, string.Empty));

        public async Task<ProcessRunResult> RunAsync(
            string fileName,
            IReadOnlyList<string> arguments,
            CancellationToken cancellationToken = default)
        {
            Invocations.Add(new Invocation(fileName, arguments.ToArray()));
            return await OnRunAsync(fileName, arguments, cancellationToken).ConfigureAwait(false);
        }
    }

    private sealed record Invocation(
        string FileName,
        IReadOnlyList<string> Arguments);

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"net-code-graph-tests-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string GetPath(string relativePath) => System.IO.Path.Combine(Path, relativePath);

        public string WriteFile(string relativePath, string contents)
        {
            var fullPath = GetPath(relativePath);
            var directory = System.IO.Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(fullPath, contents);
            return fullPath;
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, recursive: true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
