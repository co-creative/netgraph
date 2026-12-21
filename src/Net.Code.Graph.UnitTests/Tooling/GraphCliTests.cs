using System.Text.Json;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    [Test]
    public async Task Inspect_json_outputs_graph_summary()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["inspect", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("isDirected").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(3);
        await Assert.That(document.RootElement.GetProperty("edgeCount").GetInt32()).IsEqualTo(3);
    }

    [Test]
    public async Task Inspect_json_outputs_graph_summary_for_dot_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["inspect", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("isDirected").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(3);
        await Assert.That(document.RootElement.GetProperty("edgeCount").GetInt32()).IsEqualTo(3);
    }

    [Test]
    public async Task Inspect_json_outputs_graph_summary_for_gml_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.gml", DirectedWeightedGml);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["inspect", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("isDirected").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("vertexCount").GetInt32()).IsEqualTo(3);
        await Assert.That(document.RootElement.GetProperty("edgeCount").GetInt32()).IsEqualTo(3);
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(File.Exists(outputPath)).IsTrue();
        var dot = File.ReadAllText(outputPath);
        await Assert.That(dot).Contains("digraph \"G\" {");
        await Assert.That(dot).Contains("\"A\" -> \"B\";");
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(File.Exists(outputPath)).IsTrue();
        await Assert.That(processRunner.Invocations).HasSingleItem();
        await Assert.That(processRunner.Invocations[0].FileName).IsEqualTo("dot");
        await Assert.That(processRunner.Invocations[0].Arguments).Contains("-Tsvg");
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(5);
        await Assert.That(console.ErrorText).Contains("Graphviz 'dot' executable was not found");
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(processRunner.Invocations).IsEmpty();
        var svg = System.Xml.Linq.XDocument.Load(outputPath);
        await Assert.That(svg.Root!.Name.LocalName).IsEqualTo("svg");
        await Assert.That(svg.Descendants(svg.Root.Name.Namespace + "rect")).IsNotEmpty();
    }

    [Test]
    [Arguments("msagl", "png")]
    [Arguments("msagl", "dot")]
    [Arguments("circo", "svg")]
    public async Task Render_rejects_an_unsupported_layout_and_format(string layout, string format)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedWeightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["render", "--input", inputPath, "--format", format, "--layout", layout],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("layout", StringComparison.OrdinalIgnoreCase);
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(File.Exists(outputPath)).IsTrue();
        await Assert.That(File.ReadAllText(outputPath)).Contains("digraph");
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();

        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("algorithm").GetString()).IsEqualTo("dijkstra");
        await Assert.That(document.RootElement.GetProperty("reachable").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("distance").GetDouble()).IsEqualTo(3d);

        var path = document.RootElement.GetProperty("path").EnumerateArray().Select(value => value.GetString()!).ToArray();
        await Assert.That(path).IsEquivalentTo(["A", "B", "C"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_shortest_path_returns_algorithm_error_for_missing_weight_key()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.graphml", DirectedUnweightedGraphMl);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "shortest-path", "--input", inputPath, "--source", "A", "--target", "C"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(console.ErrorText).Contains("missing required weight key 'weight'");
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("reachable").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("distance").GetDouble()).IsEqualTo(5d);
    }

    [Test]
    public async Task Run_shortest_path_supports_dot_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "shortest-path", "--input", inputPath, "--source", "A", "--target", "C", "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("reachable").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("distance").GetDouble()).IsEqualTo(3d);
    }

    [Test]
    public async Task Run_shortest_path_supports_gml_input()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.gml", DirectedWeightedGml);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "shortest-path", "--input", inputPath, "--source", "A", "--target", "C", "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("reachable").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("distance").GetDouble()).IsEqualTo(3d);
    }

    [Test]
    public async Task Run_traversal_supports_bfs()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", DirectedWeightedDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "traversal", "--input", inputPath, "--start", "A", "--strategy", "bfs", "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("strategy").GetString()).IsEqualTo("bfs");
        var order = document.RootElement.GetProperty("visitOrder").EnumerateArray().Select(value => value.GetString()!).ToArray();
        await Assert.That(order).IsEquivalentTo(["A", "B", "C"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_traversal_reverse_follows_edges_backwards()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("needs.dot", "digraph { WebApp -> Api; WebApp -> Auth; Api -> Domain; Auth -> Domain; Domain -> Persistence; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "traversal", "--input", inputPath, "--start", "Domain", "--reverse", "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("reverse").GetBoolean()).IsTrue();
        var order = document.RootElement.GetProperty("visitOrder").EnumerateArray().Select(value => value.GetString()!).ToArray();
        await Assert.That(order).IsEquivalentTo(["Domain", "Api", "Auth", "WebApp"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_topological_sort_outputs_order_for_dag()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("dag.dot", DirectedAcyclicDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "topological-sort", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("hasCycle").GetBoolean()).IsFalse();
        await Assert.That(document.RootElement.GetProperty("order").GetArrayLength()).IsEqualTo(5);
    }

    [Test]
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

        await Assert.That(weakExitCode).IsEqualTo(0);
        await Assert.That(strongExitCode).IsEqualTo(0);

        using var weakDocument = JsonDocument.Parse(weakConsole.OutputText);
        using var strongDocument = JsonDocument.Parse(strongConsole.OutputText);

        await Assert.That(weakDocument.RootElement.GetProperty("kind").GetString()).IsEqualTo("weak");
        await Assert.That(weakDocument.RootElement.GetProperty("components").GetArrayLength()).IsEqualTo(2);

        await Assert.That(strongDocument.RootElement.GetProperty("kind").GetString()).IsEqualTo("strong");
        await Assert.That(strongDocument.RootElement.GetProperty("components").GetArrayLength()).IsEqualTo(4);
    }

    [Test]
    public async Task Run_cut_vertices_returns_articulation_points()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cut.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "cut-vertices", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var vertices = document.RootElement.GetProperty("vertices").EnumerateArray().Select(value => value.GetString()!).ToArray();
        await Assert.That(vertices).IsEquivalentTo(["B", "C", "E"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("shortest-path", "--source", "A", "--target", "B", "--algorithm", "nonsense")]
    [Arguments("traversal", "--start", "A", "--strategy", "nonsense")]
    [Arguments("components", "--kind", "nonsense")]
    public async Task Run_with_an_unknown_option_value_is_a_usage_error(string command, params string[] options)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("route.dot", "digraph { A -> B [weight=1]; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", command, "--input", inputPath, .. options],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(1);
    }

    [Test]
    public async Task Run_bridges_never_reports_a_parallel_edge()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("parallel.dot", "graph { A -- B; A -- B; B -- C; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "bridges", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var bridges = document.RootElement
            .GetProperty("bridges")
            .EnumerateArray()
            .Select(value => $"{value.GetProperty("source").GetString()}-{value.GetProperty("target").GetString()}")
            .ToArray();
        await Assert.That(bridges).IsEquivalentTo(["B-C"], CollectionOrdering.Matching);
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("vertices").GetArrayLength()).IsEqualTo(199_999);
    }

    [Test]
    public async Task Run_bridges_returns_cut_edges()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("cut.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "bridges", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var bridges = document.RootElement
            .GetProperty("bridges")
            .EnumerateArray()
            .Select(value => $"{value.GetProperty("source").GetString()}-{value.GetProperty("target").GetString()}")
            .ToArray();
        await Assert.That(bridges).IsEquivalentTo(["A-B", "B-C", "C-D", "C-E", "E-F"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_maximal_matching_returns_greedy_matching()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("matching.dot", UndirectedMatchingDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "maximal-matching", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var matches = document.RootElement
            .GetProperty("edges")
            .EnumerateArray()
            .Select(value => $"{value.GetProperty("source").GetString()}-{value.GetProperty("target").GetString()}")
            .ToArray();
        await Assert.That(matches).IsEquivalentTo(["U1-V1", "U2-V2"], CollectionOrdering.Matching);
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();
        await Assert.That(console.OutputLines).IsEquivalentTo(["inputDirected: true", "isIsomorphic: true", "map: a -> 1", "map: b -> 3", "map: c -> 2"], CollectionOrdering.Matching);
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("inputDirected").GetBoolean()).IsFalse();
        await Assert.That(document.RootElement.GetProperty("isIsomorphic").GetBoolean()).IsFalse();
        await Assert.That(document.RootElement.GetProperty("mapping").EnumerateObject()).IsEmpty();
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(console.ErrorLines).Contains("Both graphs must be directed, or both undirected.");
    }

    [Test]
    public async Task Run_coloring_returns_deterministic_greedy_coloring()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("coloring.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "coloring", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("colorCount").GetInt32()).IsEqualTo(2);
        var colors = document.RootElement.GetProperty("colors");
        await Assert.That(colors.GetProperty("C").GetInt32()).IsEqualTo(colors.GetProperty("A").GetInt32());
        await Assert.That(colors.GetProperty("B").GetInt32()).IsNotEqualTo(colors.GetProperty("A").GetInt32());
    }

    private const string TwoTrianglesDot = """
        graph G {
          a -- b; b -- c; a -- c;
          c -- d;
          d -- e; e -- f; d -- f;
        }
        """;

    [Test]
    [Arguments("louvain")]
    [Arguments("leiden")]
    public async Task Run_communities_splits_two_triangles_at_the_bridge(string algorithm)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("triangles.dot", TwoTrianglesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--algorithm", algorithm, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("algorithm").GetString()).IsEqualTo(algorithm);
        await Assert.That(document.RootElement.GetProperty("inputDirected").GetBoolean()).IsFalse();
        await Assert.That(document.RootElement.GetProperty("modularity").GetDouble()).IsEqualTo(5d / 14d).Within(1e-12);
        var communities = document.RootElement.GetProperty("communities").EnumerateArray()
            .Select(community => string.Join(",", community.EnumerateArray().Select(vertex => vertex.GetString())))
            .ToArray();
        await Assert.That(communities).IsEquivalentTo(["a,b,c", "d,e,f"], CollectionOrdering.Matching);
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var communities = document.RootElement.GetProperty("communities").EnumerateArray()
            .Select(community => string.Join(",", community.EnumerateArray().Select(vertex => vertex.GetString())))
            .ToArray();
        await Assert.That(communities).IsEquivalentTo(["a,b,c,d", "e,f,g,h"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_communities_prints_text_with_seed_and_resolution()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("triangles.dot", TwoTrianglesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--resolution", "0.5", "--seed", "3"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).Contains("algorithm: louvain");
        await Assert.That(console.OutputLines).Contains("communityCount: 2");
        await Assert.That(console.OutputLines).Contains("community: 0 -> a, b, c");
        await Assert.That(console.OutputLines).Contains("community: 1 -> d, e, f");
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var communities = document.RootElement.GetProperty("communities").EnumerateArray()
            .Select(community => string.Join(",", community.EnumerateArray().Select(vertex => vertex.GetString())))
            .ToArray();
        await Assert.That(communities).IsEquivalentTo(["a,b", "c,d"], CollectionOrdering.Matching);
    }

    [Test]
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

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var communities = document.RootElement.GetProperty("communities").EnumerateArray()
            .Select(community => string.Join(",", community.EnumerateArray().Select(vertex => vertex.GetString())))
            .ToArray();
        await Assert.That(communities).IsEquivalentTo(["a,d", "b,c"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("--algorithm", "girvan-newman")]
    [Arguments("--resolution", "-1")]
    public async Task Run_communities_rejects_bad_options_with_a_usage_error(string option, string value)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("triangles.dot", TwoTrianglesDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, option, value],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorLines).IsNotEmpty();
    }

    [Test]
    [Arguments("w", "-2")]
    [Arguments("w", "heavy")]
    [Arguments("missing", "1")]
    public async Task Run_communities_reports_bad_weights_as_an_algorithm_error(string weightKey, string weight)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("pair.dot", $"graph G {{ a -- b [w=\"{weight}\"]; }}");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "communities", "--input", inputPath, "--weight-key", weightKey],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(4);
        await Assert.That(console.ErrorLines).IsNotEmpty();
    }

    [Test]
    public async Task Run_resilience_returns_connectivity_metrics()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("resilience.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "resilience", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("isConnected").GetBoolean()).IsTrue();
        await Assert.That(document.RootElement.GetProperty("edgeConnectivity").GetInt32()).IsEqualTo(1);
        await Assert.That(document.RootElement.GetProperty("vertexConnectivity").GetInt32()).IsEqualTo(1);
    }

    [Test]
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

            await Assert.That(exitCode).IsEqualTo(0);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Test]
    public async Task Render_without_output_never_overwrites_a_dot_input()
    {
        using var temp = new TempDirectory();
        const string original = "digraph G { A -> B; }";
        var inputPath = temp.WriteFile("graph.dot", original);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["render", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(File.ReadAllText(inputPath)).IsEqualTo(original);
        await Assert.That(File.Exists(temp.GetPath("graph.out.dot"))).IsTrue();
    }

    [Test]
    [Arguments("gml", "graph.gml")]
    [Arguments("graphml", "graph.graphml")]
    [Arguments("dot", "graph.dot")]
    public async Task Convert_writes_every_format_and_keeps_attributes(string to, string expectedFile)
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", "digraph G { A [color=red]; A -> B [weight=2.5]; }");
        var console = new RecordingConsole();
        var outputPath = Path.ChangeExtension(inputPath, null) + "-copy" + Path.GetExtension(expectedFile);

        var exitCode = await GraphCli.RunAsync(["convert", "--input", inputPath, "--to", to, "--output", outputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        var copy = Net.Code.Graph.Serialization.GraphReader.ReadFile(outputPath);
        await Assert.That(copy.IsDirected).IsTrue();
        await Assert.That(copy.Vertices).IsEquivalentTo(["A", "B"], CollectionOrdering.Matching);
        await Assert.That(copy.Edges[0].Attributes["weight"]).IsEqualTo("2.5");
        await Assert.That(copy.VertexAttributes["A"]["color"]).IsEqualTo("red");
    }

    [Test]
    public async Task Convert_rejects_an_unknown_format()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("graph.dot", "digraph G { A -> B; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["convert", "--input", inputPath, "--to", "png"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(console.ErrorText).Contains("Unknown format 'png'");
    }

    [Test]
    public async Task Convert_without_output_never_overwrites_a_dot_input()
    {
        using var temp = new TempDirectory();
        const string original = "digraph G { A -> B; }";
        var inputPath = temp.WriteFile("graph.dot", original);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["convert", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(File.ReadAllText(inputPath)).IsEqualTo(original);
        await Assert.That(File.Exists(temp.GetPath("graph.out.dot"))).IsTrue();
    }

    [Test]
    public async Task Run_pagerank_outputs_scores()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("pagerank.dot", DirectedPageRankDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "pagerank", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("converged").GetBoolean()).IsTrue();
        var scores = document.RootElement.GetProperty("scores");
        var a = scores.GetProperty("A").GetDouble();
        var b = scores.GetProperty("B").GetDouble();
        await Assert.That(a > b).IsTrue();
    }

    [Test]
    public async Task Run_centrality_outputs_closeness_and_betweenness()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("centrality.dot", UndirectedCutVertexDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["run", "centrality", "--input", inputPath, "--json"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var closeness = document.RootElement.GetProperty("closeness");
        var betweenness = document.RootElement.GetProperty("betweenness");
        await Assert.That(closeness.GetProperty("C").GetDouble() > closeness.GetProperty("A").GetDouble()).IsTrue();
        await Assert.That(betweenness.GetProperty("C").GetDouble() > betweenness.GetProperty("A").GetDouble()).IsTrue();
    }

    [Test]
    public async Task Unknown_command_returns_usage_error()
    {
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(
            ["does-not-exist"],
            console,
            new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(1);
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
}
