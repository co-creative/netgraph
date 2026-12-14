using System.Text.Json;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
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
    public async Task Render_svg_with_msagl_layout_needs_no_graphviz()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var outputPath = temp.GetPath("graph.svg");
        var console = new RecordingConsole();
        var processRunner = new FakeProcessRunner
        {
            OnRunAsync = (_, _, _) => throw new FileNotFoundException("dot")
        };

        var exitCode = await GraphCli.RunAsync(
            ["render", "--input", inputPath, "--format", "svg", "--layout", "msagl", "--output", outputPath],
            console,
            processRunner);

        Assert.Equal(0, exitCode);
        Assert.Empty(processRunner.Invocations);
        var svg = System.Xml.Linq.XDocument.Load(outputPath);
        Assert.Equal("svg", svg.Root!.Name.LocalName);
        Assert.NotEmpty(svg.Descendants(svg.Root.Name.Namespace + "rect"));
    }

    [Theory]
    [InlineData("msagl", "png")]
    [InlineData("msagl", "dot")]
    [InlineData("circo", "svg")]
    public async Task Render_rejects_an_unsupported_layout_and_format(string layout, string format)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["render", "--input", inputPath, "--format", format, "--layout", layout],
            console,
            new FakeProcessRunner());

        Assert.Equal(1, exitCode);
        Assert.Contains("layout", console.ErrorText, StringComparison.OrdinalIgnoreCase);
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
    public async Task Run_traversal_supports_bfs()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "traversal", "--input", inputPath, "--start", "A", "--strategy", "bfs", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal("bfs", document.RootElement.GetProperty("strategy").GetString());
        var order = document.RootElement.GetProperty("visitOrder").EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.Equal(["A", "B", "C"], order);
    }

    [Fact]
    public async Task Run_traversal_reverse_follows_edges_backwards()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("needs.dot", "digraph { WebApp -> Api; WebApp -> Auth; Api -> Domain; Auth -> Domain; Domain -> Persistence; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "traversal", "--input", inputPath, "--start", "Domain", "--reverse", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("reverse").GetBoolean());
        var order = document.RootElement.GetProperty("visitOrder").EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.Equal(["Domain", "Api", "Auth", "WebApp"], order);
    }

    [Fact]
    public async Task Run_topological_sort_outputs_order_for_dag()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("dag.dot", DirectedAcyclicDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "topological-sort", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.False(document.RootElement.GetProperty("hasCycle").GetBoolean());
        Assert.Equal(5, document.RootElement.GetProperty("order").GetArrayLength());
    }

    [Fact]
    public async Task Run_components_supports_weak_and_strong_modes()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("components.dot", DirectedComponentsDot);
        var weakConsole = new RecordingConsole();
        var strongConsole = new RecordingConsole();

        var weakExitCode = await GraphCli.RunAsync(
            ["run", "components", "--input", inputPath, "--kind", "weak", "--json"],
            weakConsole,
            new FakeProcessRunner());
        var strongExitCode = await GraphCli.RunAsync(
            ["run", "components", "--input", inputPath, "--kind", "strong", "--json"],
            strongConsole,
            new FakeProcessRunner());

        Assert.Equal(0, weakExitCode);
        Assert.Equal(0, strongExitCode);

        using var weakDocument = JsonDocument.Parse(weakConsole.OutputText);
        using var strongDocument = JsonDocument.Parse(strongConsole.OutputText);

        Assert.Equal("weak", weakDocument.RootElement.GetProperty("kind").GetString());
        Assert.Equal(2, weakDocument.RootElement.GetProperty("components").GetArrayLength());

        Assert.Equal("strong", strongDocument.RootElement.GetProperty("kind").GetString());
        Assert.Equal(4, strongDocument.RootElement.GetProperty("components").GetArrayLength());
    }

    [Fact]
    public async Task Run_cut_vertices_returns_articulation_points()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cut.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "cut-vertices", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var vertices = document.RootElement.GetProperty("vertices").EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.Equal(["B", "C", "E"], vertices);
    }

    [Theory]
    [InlineData("shortest-path", "--source", "A", "--target", "B", "--algorithm", "nonsense")]
    [InlineData("traversal", "--start", "A", "--strategy", "nonsense")]
    [InlineData("components", "--kind", "nonsense")]
    public async Task Run_with_an_unknown_option_value_is_a_usage_error(string command, params string[] options)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("route.dot", "digraph { A -> B [weight=1]; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", command, "--input", inputPath, .. options],
            console,
            new FakeProcessRunner());

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public async Task Run_bridges_never_reports_a_parallel_edge()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("parallel.dot", "graph { A -- B; A -- B; B -- C; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "bridges", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var bridges = document.RootElement
            .GetProperty("bridges")
            .EnumerateArray()
            .Select(value => $"{value.GetProperty("source").GetString()}-{value.GetProperty("target").GetString()}")
            .ToArray();
        Assert.Equal(["B-C"], bridges);
    }

    [Fact]
    public async Task Run_cut_vertices_handles_a_long_chain()
    {
        using var temp = new TempDirectory();
        var chain = string.Join(" ", Enumerable.Range(0, 200_000).Select(index => $"v{index} -- v{index + 1};"));
        var inputPath = temp.WriteFile("chain.dot", $"graph {{ {chain} }}");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "cut-vertices", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(199_999, document.RootElement.GetProperty("vertices").GetArrayLength());
    }

    [Fact]
    public async Task Run_bridges_returns_cut_edges()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cut.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "bridges", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var bridges = document.RootElement
            .GetProperty("bridges")
            .EnumerateArray()
            .Select(value => $"{value.GetProperty("source").GetString()}-{value.GetProperty("target").GetString()}")
            .ToArray();
        Assert.Equal(["A-B", "B-C", "C-D", "C-E", "E-F"], bridges);
    }

    [Fact]
    public async Task Run_maximal_matching_returns_greedy_matching()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("matching.dot", UndirectedMatchingDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "maximal-matching", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var matches = document.RootElement
            .GetProperty("edges")
            .EnumerateArray()
            .Select(value => $"{value.GetProperty("source").GetString()}-{value.GetProperty("target").GetString()}")
            .ToArray();
        Assert.Equal(["U1-V1", "U2-V2"], matches);
    }

    [Fact]
    public async Task Run_isomorphism_prints_the_vertex_mapping()
    {
        using var temp = new TempDirectory();
        var firstPath = temp.WriteFile("first.dot", "digraph { a -> b; b -> c; c -> a; }");
        var secondPath = temp.WriteFile("second.gml", "graph [ directed 1 node [ id 1 ] node [ id 2 ] node [ id 3 ] edge [ source 2 target 1 ] edge [ source 3 target 2 ] edge [ source 1 target 3 ] ]");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "isomorphism", firstPath, secondPath],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);
        Assert.Equal(["inputDirected: true", "isIsomorphic: true", "map: a -> 1", "map: b -> 3", "map: c -> 2"], console.OutputLines);
    }

    [Fact]
    public async Task Run_isomorphism_json_reports_graphs_that_differ()
    {
        using var temp = new TempDirectory();
        var cyclePath = temp.WriteFile("cycle.dot", "graph { a -- b; b -- c; c -- d; d -- e; e -- f; f -- a; }");
        var trianglesPath = temp.WriteFile("triangles.dot", "graph { a -- b; b -- c; c -- a; d -- e; e -- f; f -- d; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "isomorphism", cyclePath, trianglesPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.False(document.RootElement.GetProperty("inputDirected").GetBoolean());
        Assert.False(document.RootElement.GetProperty("isIsomorphic").GetBoolean());
        Assert.Empty(document.RootElement.GetProperty("mapping").EnumerateObject());
    }

    [Fact]
    public async Task Run_isomorphism_rejects_a_directed_and_an_undirected_graph()
    {
        using var temp = new TempDirectory();
        var directedPath = temp.WriteFile("directed.dot", "digraph { a -> b; }");
        var undirectedPath = temp.WriteFile("undirected.dot", "graph { a -- b; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "isomorphism", directedPath, undirectedPath],
            console,
            new FakeProcessRunner());

        Assert.Equal(4, exitCode);
        Assert.Contains("Both graphs must be directed, or both undirected.", console.ErrorLines);
    }

    [Fact]
    public async Task Run_coloring_returns_deterministic_greedy_coloring()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("coloring.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "coloring", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(2, document.RootElement.GetProperty("colorCount").GetInt32());
        var colors = document.RootElement.GetProperty("colors");
        Assert.Equal(colors.GetProperty("A").GetInt32(), colors.GetProperty("C").GetInt32());
        Assert.NotEqual(colors.GetProperty("A").GetInt32(), colors.GetProperty("B").GetInt32());
    }

    private const string TwoTrianglesDot = """
        graph G {
          a -- b; b -- c; a -- c;
          c -- d;
          d -- e; e -- f; d -- f;
        }
        """;

    [Theory]
    [InlineData("louvain")]
    [InlineData("leiden")]
    public async Task Run_communities_splits_two_triangles_at_the_bridge(string algorithm)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("triangles.dot", TwoTrianglesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--algorithm", algorithm, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(algorithm, document.RootElement.GetProperty("algorithm").GetString());
        Assert.False(document.RootElement.GetProperty("inputDirected").GetBoolean());
        Assert.Equal(5d / 14d, document.RootElement.GetProperty("modularity").GetDouble(), 1e-12);
        var communities = document.RootElement.GetProperty("communities").EnumerateArray()
            .Select(community => string.Join(",", community.EnumerateArray().Select(vertex => vertex.GetString())))
            .ToArray();
        Assert.Equal(["a,b,c", "d,e,f"], communities);
    }

    [Fact]
    public async Task Run_communities_with_label_propagation_splits_two_cliques()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cliques.dot", """
            graph G {
              a -- b; a -- c; a -- d; b -- c; b -- d; c -- d;
              e -- f; e -- g; e -- h; f -- g; f -- h; g -- h;
              d -- e;
            }
            """);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--algorithm", "label-propagation", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var communities = document.RootElement.GetProperty("communities").EnumerateArray()
            .Select(community => string.Join(",", community.EnumerateArray().Select(vertex => vertex.GetString())))
            .ToArray();
        Assert.Equal(["a,b,c,d", "e,f,g,h"], communities);
    }

    [Fact]
    public async Task Run_communities_prints_text_with_seed_and_resolution()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("triangles.dot", TwoTrianglesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--resolution", "0.5", "--seed", "3"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("algorithm: louvain", console.OutputLines);
        Assert.Contains("communityCount: 2", console.OutputLines);
        Assert.Contains("community: 0 -> a, b, c", console.OutputLines);
        Assert.Contains("community: 1 -> d, e, f", console.OutputLines);
    }

    [Fact]
    public async Task Run_communities_reads_weights_from_the_weight_key()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("square.dot", """
            graph G {
              a -- b [w=10]; b -- c [w=1]; c -- d [w=10]; d -- a [w=1];
            }
            """);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--algorithm", "leiden", "--weight-key", "w", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var communities = document.RootElement.GetProperty("communities").EnumerateArray()
            .Select(community => string.Join(",", community.EnumerateArray().Select(vertex => vertex.GetString())))
            .ToArray();
        Assert.Equal(["a,b", "c,d"], communities);
    }

    [Fact]
    public async Task Run_communities_reads_the_weight_attribute_without_an_option()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("square.dot", """
            graph G {
              a -- b [weight=1]; b -- c [weight=10]; c -- d [weight=1]; d -- a [weight=10];
            }
            """);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--algorithm", "leiden", "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var communities = document.RootElement.GetProperty("communities").EnumerateArray()
            .Select(community => string.Join(",", community.EnumerateArray().Select(vertex => vertex.GetString())))
            .ToArray();
        Assert.Equal(["a,d", "b,c"], communities);
    }

    [Theory]
    [InlineData("--algorithm", "girvan-newman")]
    [InlineData("--resolution", "-1")]
    public async Task Run_communities_rejects_bad_options_with_a_usage_error(string option, string value)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("triangles.dot", TwoTrianglesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, option, value],
            console,
            new FakeProcessRunner());

        Assert.Equal(1, exitCode);
        Assert.NotEmpty(console.ErrorLines);
    }

    [Theory]
    [InlineData("w", "-2")]
    [InlineData("w", "heavy")]
    [InlineData("missing", "1")]
    public async Task Run_communities_reports_bad_weights_as_an_algorithm_error(string weightKey, string weight)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("pair.dot", $"graph G {{ a -- b [w=\"{weight}\"]; }}");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--weight-key", weightKey],
            console,
            new FakeProcessRunner());

        Assert.Equal(4, exitCode);
        Assert.NotEmpty(console.ErrorLines);
    }

    [Fact]
    public async Task Run_resilience_returns_connectivity_metrics()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("resilience.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "resilience", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("isConnected").GetBoolean());
        Assert.Equal(1, document.RootElement.GetProperty("edgeConnectivity").GetInt32());
        Assert.Equal(1, document.RootElement.GetProperty("vertexConnectivity").GetInt32());
    }

    [Fact]
    public async Task Decimal_options_use_a_dot_whatever_the_culture()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("pagerank.dot", DirectedPageRankDot);
        var console = new RecordingConsole();
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("nl-BE");
        try
        {
            var exitCode = await GraphCli.RunAsync(
                ["run", "pagerank", "--input", inputPath, "--damping", "0.5", "--json"],
                console,
                new FakeProcessRunner());

            Assert.Equal(0, exitCode);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task Render_without_output_never_overwrites_a_dot_input()
    {
        using var temp = new TempDirectory();
        const string original = "digraph G { A -> B; }";
        var inputPath = temp.WriteFile("graph.dot", original);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["render", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Equal(original, File.ReadAllText(inputPath));
        Assert.True(File.Exists(temp.GetPath("graph.out.dot")));
    }

    [Theory]
    [InlineData("gml", "graph.gml")]
    [InlineData("graphml", "graph.graphml")]
    [InlineData("dot", "graph.dot")]
    public async Task Convert_writes_every_format_and_keeps_attributes(string to, string expectedFile)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", "digraph G { A [color=red]; A -> B [weight=2.5]; }");
        var console = new RecordingConsole();
        var outputPath = Path.ChangeExtension(inputPath, null) + "-copy" + Path.GetExtension(expectedFile);

        var exitCode = await GraphCli.RunAsync(["convert", "--input", inputPath, "--to", to, "--output", outputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        var copy = Net.Code.Graph.Serialization.GraphReader.ReadFile(outputPath);
        Assert.True(copy.IsDirected);
        Assert.Equal(["A", "B"], copy.Vertices);
        Assert.Equal("2.5", copy.Edges[0].Attributes["weight"]);
        Assert.Equal("red", copy.VertexAttributes["A"]["color"]);
    }

    [Fact]
    public async Task Convert_rejects_an_unknown_format()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", "digraph G { A -> B; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["convert", "--input", inputPath, "--to", "png"], console, new FakeProcessRunner());

        Assert.Equal(1, exitCode);
        Assert.Contains("Unknown format 'png'", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Convert_without_output_never_overwrites_a_dot_input()
    {
        using var temp = new TempDirectory();
        const string original = "digraph G { A -> B; }";
        var inputPath = temp.WriteFile("graph.dot", original);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["convert", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Equal(original, File.ReadAllText(inputPath));
        Assert.True(File.Exists(temp.GetPath("graph.out.dot")));
    }

    [Fact]
    public async Task Run_pagerank_outputs_scores()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("pagerank.dot", DirectedPageRankDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "pagerank", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.True(document.RootElement.GetProperty("converged").GetBoolean());
        var scores = document.RootElement.GetProperty("scores");
        var a = scores.GetProperty("A").GetDouble();
        var b = scores.GetProperty("B").GetDouble();
        Assert.True(a > b);
    }

    [Fact]
    public async Task Run_centrality_outputs_closeness_and_betweenness()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("centrality.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "centrality", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var closeness = document.RootElement.GetProperty("closeness");
        var betweenness = document.RootElement.GetProperty("betweenness");
        Assert.True(closeness.GetProperty("C").GetDouble() > closeness.GetProperty("A").GetDouble());
        Assert.True(betweenness.GetProperty("C").GetDouble() > betweenness.GetProperty("A").GetDouble());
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

    private const string DirectedAcyclicDot = """
        digraph "G" {
          WebApp -> Api;
          WebApp -> Auth;
          Api -> Domain;
          Auth -> Domain;
          Domain -> Persistence;
        }
        """;

    private const string DirectedComponentsDot = """
        digraph "G" {
          A -> B;
          B -> A;
          B -> C;
          D -> E;
        }
        """;

    private const string UndirectedCutVertexDot = """
        graph "G" {
          A -- B;
          B -- C;
          C -- D;
          C -- E;
          E -- F;
        }
        """;

    private const string UndirectedMatchingDot = """
        graph "G" {
          U1 -- V1;
          U1 -- V2;
          U2 -- V2;
          U2 -- V3;
          U3 -- V1;
        }
        """;

    private const string DirectedPageRankDot = """
        digraph "G" {
          A -> B;
          A -> C;
          A -> D;
          B -> A;
          C -> A;
          D -> A;
        }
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
