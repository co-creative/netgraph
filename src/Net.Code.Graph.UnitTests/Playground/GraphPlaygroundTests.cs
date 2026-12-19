extern alias PlaygroundApp;

using PlaygroundApp::Net.Code.Graph.Playground;

namespace Net.Code.Graph.UnitTests.Playground;

public sealed class GraphPlaygroundTests
{
    private const string WeightedDot = """
        digraph Roads {
          graph [label="Roads"];
          A -> B [weight=2];
          B -> C [weight=2.5];
          A -> C [weight=9];
        }
        """;

    private static AnalysisResult Ask(string text, string key, string? from = null, string? to = null) =>
        Analyses.Run(Analyses.Find(key)!, GraphPlayground.Load(text), from, to);

    [Fact]
    public void Load_renders_a_view_and_infers_the_weight_key()
    {
        var graph = GraphPlayground.Load(WeightedDot);

        Assert.Null(graph.Error);
        Assert.Equal("weight", graph.WeightKey);
        Assert.Equal("graph.dot", graph.FileName);
        Assert.Equal(["A", "B", "C"], graph.Vertices);
        Assert.StartsWith("<!DOCTYPE html>", graph.Html.TrimStart(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<title>Roads</title>", graph.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_counts_steps_when_an_edge_has_no_weight()
    {
        var graph = GraphPlayground.Load("graph G { A -- B [weight=1]; B -- C; }");

        Assert.Null(graph.Error);
        Assert.Null(graph.WeightKey);
    }

    [Theory]
    [InlineData("digraph G { A -> ")]
    [InlineData("this is not a graph")]
    public void Load_reports_unreadable_text_without_throwing(string text)
    {
        var graph = GraphPlayground.Load(text);

        Assert.False(string.IsNullOrWhiteSpace(graph.Error));
        Assert.Null(graph.Document);
        Assert.Empty(graph.Html);
        Assert.Empty(graph.Vertices);
        Assert.All(Analyses.All, analysis => Assert.NotNull(Analyses.WhyUnavailable(analysis, graph)));
    }

    [Fact]
    public void Shortest_path_uses_weights_when_the_graph_has_them()
    {
        var result = Ask(WeightedDot, "path", "A", "C");

        Assert.Equal("A -> B -> C (cost 4.5)", result.Answer);
        Assert.Equal(("A", "C"), (result.From, result.To));
        Assert.Equal("graph run shortest-path --input graph.dot --source A --target C", result.Cli);
    }

    [Fact]
    public void Alternative_routes_list_the_cheapest_paths_in_order()
    {
        var result = Ask("graph G { A -- B; B -- C; A -- D; D -- C; A -- E; E -- F; F -- C; A -- G; G -- H; H -- I; I -- C; }", "routes", "A", "C");

        Assert.Equal(
            string.Join(Environment.NewLine, "1. A -> B -> C (cost 2)", "2. A -> D -> C (cost 2)", "3. A -> E -> F -> C (cost 3)"),
            result.Answer);
        Assert.Equal("graph run k-shortest-paths --input graph.dot --source A --target C --k 3", result.Cli);
        Assert.Contains("graph.KShortestPaths(\"A\", \"C\", 3)", result.CSharp, StringComparison.Ordinal);
    }

    [Fact]
    public void Alternative_routes_say_when_there_is_none()
    {
        var result = Ask("digraph G { A -> B; }", "routes", "B", "A");

        Assert.Equal("There is no path from B to A along the edge directions.", result.Answer);
        Assert.Contains("Console.WriteLine(\"No path\");", result.CSharp, StringComparison.Ordinal);
    }

    [Fact]
    public void Shortest_path_counts_steps_in_an_unweighted_graph() =>
        Assert.Equal("A -> B -> C (cost 2)", Ask("graph G { A -- B; B -- C; A -- D; D -- C; }", "path", "A", "C").Answer);

    [Fact]
    public void Shortest_path_says_when_there_is_none() =>
        Assert.Equal("There is no path from B to A along the edge directions.", Ask("digraph G { A -> B; C; }", "path", "B", "A").Answer);

    [Fact]
    public void Shortest_path_with_a_negative_weight_uses_Bellman_Ford_and_says_why()
    {
        var result = Ask("digraph G { A -> B [weight=-1]; }", "path", "A", "B");

        Assert.Equal("A -> B (cost -1)", result.Answer);
        Assert.StartsWith("Bellman–Ford: An edge has a negative 'weight'", result.Reason, StringComparison.Ordinal);
        Assert.Equal("graph run shortest-path --input graph.dot --source A --target B --algorithm bellman-ford", result.Cli);
        Assert.Contains("graph.BellmanFord(\"A\", link => link.Weight)", result.CSharp, StringComparison.Ordinal);
        Assert.Equal("verified: optimal", result.Verdict!.Label);
    }

    [Fact]
    public void Shortest_path_reports_a_negative_cycle()
    {
        var result = Ask("digraph G { A -> B [weight=1]; B -> A [weight=-2]; B -> C [weight=1]; }", "path", "A", "C");

        Assert.StartsWith("There is no shortest path: the negative cycle ", result.Answer, StringComparison.Ordinal);
        Assert.Contains("A -> B -> A", result.Answer, StringComparison.Ordinal);
        Assert.True(result.Verdict!.IsValid);
    }

    [Fact]
    public void Shortest_path_on_an_undirected_graph_with_a_negative_weight_explains_the_cycle()
    {
        var result = Ask("graph G { A -- B [weight=-1]; }", "path", "A", "B");

        Assert.Contains("negative cycle", result.Answer, StringComparison.Ordinal);
        Assert.Empty(result.CSharp);
        Assert.StartsWith("Bellman–Ford: ", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Shortest_path_with_non_negative_weights_names_Dijkstra()
    {
        Assert.StartsWith("Dijkstra: No edge has a negative 'weight'", Ask(WeightedDot, "path", "A", "C").Reason, StringComparison.Ordinal);
        Assert.Null(Ask("digraph G { A -> B; }", "path", "A", "B").Reason);
    }

    [Fact]
    public void Matching_is_maximum_on_a_bipartite_graph_and_maximal_otherwise()
    {
        var bipartite = Ask("graph G { U1 -- V1; U1 -- V2; U2 -- V1; }", "matching");
        var triangle = Ask("graph G { A -- B; B -- C; C -- A; }", "matching");

        Assert.Equal("2 pairs: U1 -- V2, U2 -- V1", bipartite.Answer);
        Assert.StartsWith("Hopcroft–Karp: The graph is bipartite", bipartite.Reason, StringComparison.Ordinal);
        Assert.Equal("verified: optimal", bipartite.Verdict!.Label);
        Assert.Equal("graph run bipartite-matching --input graph.dot", bipartite.Cli);
        Assert.StartsWith("Greedy maximal matching: The graph is not bipartite", triangle.Reason, StringComparison.Ordinal);
        Assert.Equal("graph run maximal-matching --input graph.dot", triangle.Cli);
    }

    [Fact]
    public void A_dense_graph_gets_Prim_and_a_sparse_one_Kruskal()
    {
        var dense = Ask("graph G { A -- B; A -- C; B -- C; A -- B; B -- C; A -- C; }", "tree");
        var sparse = Ask("graph G { A -- B; B -- C; }", "tree");

        Assert.StartsWith("Prim: ", dense.Reason, StringComparison.Ordinal);
        Assert.Contains("graph.PrimMinimumSpanningForest(", dense.CSharp, StringComparison.Ordinal);
        Assert.StartsWith("Kruskal: ", sparse.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Questions_with_one_algorithm_have_no_reason_line()
    {
        Assert.Null(Ask(WeightedDot, "order").Reason);
        Assert.Null(Ask(WeightedDot, "rank").Reason);
        Assert.Null(Ask(WeightedDot, "weak").Reason);
    }

    [Fact]
    public void Questions_take_their_keys_titles_and_inputs_from_the_catalogue()
    {
        Assert.All(Analyses.All, analysis =>
        {
            var question = Net.Code.Graph.Tool.Catalog.QuestionCatalog.Default.FindByPlaygroundAsk(analysis.Key)!;
            Assert.Equal(question.Title, analysis.Title);
            Assert.Equal(question.AppliesTo == "directed", analysis.DirectedOnly);
        });
        Assert.Equal(AnalysisInput.FromTo, Analyses.Find("path")!.Input);
        Assert.Equal(AnalysisInput.From, Analyses.Find("bfs")!.Input);
        Assert.Equal(AnalysisInput.None, Analyses.Find("order")!.Input);
    }

    [Fact]
    public void Questions_without_vertices_default_to_the_first_and_last_vertex()
    {
        var result = Ask(WeightedDot, "path");

        Assert.Equal(("A", "C"), (result.From, result.To));
    }

    [Fact]
    public void CSharp_for_a_weighted_graph_uses_a_record_edge_and_the_weight()
    {
        var code = Ask(WeightedDot, "path", "A", "C").CSharp;

        Assert.Contains("var graph = Graph.CreateDirected<string, Link>(", code, StringComparison.Ordinal);
        Assert.Contains("    new(\"B\", \"C\", 2.5),", code, StringComparison.Ordinal);
        Assert.Contains("var path = graph.ShortestPath(\"A\", \"C\", link => link.Weight);", code, StringComparison.Ordinal);
        Assert.Contains("record Link(string Source, string Target, double Weight) : IEdge<string>;", code, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", code, StringComparison.Ordinal);
    }

    [Fact]
    public void CSharp_for_an_unweighted_undirected_graph_uses_default_edges_and_adds_isolated_vertices()
    {
        var code = Ask("graph G { A -- \"say \\\"hi\\\"\"; Lonely; }", "path", "A", "Lonely").CSharp;

        Assert.Contains("var graph = Graph.CreateUndirected<string>(", code, StringComparison.Ordinal);
        Assert.Contains("    new(\"A\", \"say \\\"hi\\\"\"),", code, StringComparison.Ordinal);
        Assert.Contains("graph.AddVertex(\"Lonely\");", code, StringComparison.Ordinal);
        Assert.DoesNotContain("Link", code, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("graph.graphml", """
        <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
          <key id="weight" for="edge" attr.name="weight" attr.type="double" />
          <graph edgedefault="directed">
            <node id="A" /><node id="B" /><node id="C" />
            <edge source="A" target="B"><data key="weight">1</data></edge>
            <edge source="B" target="C"><data key="weight">2</data></edge>
            <edge source="A" target="C"><data key="weight">10</data></edge>
          </graph>
        </graphml>
        """)]
    [InlineData("graph.gml", """
        graph [
          directed 1
          node [ id "A" ]
          node [ id "B" ]
          node [ id "C" ]
          edge [ source "A" target "B" weight 1 ]
          edge [ source "B" target "C" weight 2 ]
          edge [ source "A" target "C" weight 10 ]
        ]
        """)]
    public void GraphML_and_GML_are_detected_from_the_text_alone(string fileName, string text)
    {
        var graph = GraphPlayground.Load(text);
        var result = Analyses.Run(Analyses.Default, graph, "A", "C");

        Assert.Null(graph.Error);
        Assert.True(graph.Document!.IsDirected);
        Assert.Equal(fileName, graph.FileName);
        Assert.Equal("A -> B -> C (cost 3)", result.Answer);
        Assert.Contains("--input " + fileName, result.Cli, StringComparison.Ordinal);
    }

    [Fact]
    public void Traversals_list_the_visit_order_and_say_what_they_cannot_reach()
    {
        const string text = "digraph G { A -> B; A -> C; B -> D; E; }";

        Assert.Equal($"A -> B -> C -> D{Environment.NewLine}1 vertex cannot be reached from A.", Ask(text, "bfs", "A").Answer);
        Assert.StartsWith("A -> B -> D -> C", Ask(text, "dfs", "A").Answer, StringComparison.Ordinal);
        Assert.Equal("graph run traversal --input graph.dot --start A --strategy dfs", Ask(text, "dfs", "A").Cli);
        Assert.Null(Ask(text, "bfs", "A").To);
    }

    [Fact]
    public void Topological_order_lists_the_order_or_names_the_cycle()
    {
        Assert.Equal("Build -> Test -> Ship", Ask("digraph G { Build -> Test; Test -> Ship; }", "order").Answer);
        Assert.StartsWith("There is no order:", Ask("digraph G { A -> B; B -> A; }", "order").Answer, StringComparison.Ordinal);
        Assert.Equal("layers", Ask("digraph G { A -> B; }", "order").View);
    }

    [Theory]
    [InlineData("order")]
    [InlineData("cycles")]
    public void Directed_only_questions_explain_why_they_do_not_apply_to_undirected_graphs(string key)
    {
        var graph = GraphPlayground.Load("graph G { A -- B; }");

        Assert.NotNull(Analyses.WhyUnavailable(Analyses.Find(key)!, graph));
        Assert.Empty(Analyses.Run(Analyses.Find(key)!, graph, null, null).CSharp);
    }

    [Fact]
    public void Components_work_for_directed_and_undirected_graphs()
    {
        Assert.Equal("2 components: {A, B} {D, C}", Ask("digraph G { A -> B; D -> C; }", "components").Answer);
        var undirected = Ask("graph G { A -- B; C; }", "components");
        Assert.Equal("2 components: {A, B} {C}", undirected.Answer);
        Assert.Contains("Graph.CreateUndirected<string>(", undirected.CSharp, StringComparison.Ordinal);
        Assert.Contains("graph.ConnectedComponents()", undirected.CSharp, StringComparison.Ordinal);
    }

    [Fact]
    public void Cycles_report_only_the_strong_components_that_contain_one()
    {
        Assert.Equal("1 strong component contains a cycle: {A, B, C}", Ask("digraph G { A -> B; B -> C; C -> A; C -> D; }", "cycles").Answer);
        Assert.StartsWith("The graph has no cycles", Ask("digraph G { A -> B; }", "cycles").Answer, StringComparison.Ordinal);
    }

    [Fact]
    public void Weak_points_list_cut_vertices_and_bridges()
    {
        var result = Ask(Samples.Read("cut-vertex-bridge"), "weak");

        Assert.Equal("Cut vertices B, C, E; bridges A -- B, B -- C, C -- D, C -- E, E -- F.", result.Answer);
        Assert.Equal("weak", result.View);
        Assert.Contains("graph run bridges --input graph.dot", result.Cli, StringComparison.Ordinal);
    }

    [Fact]
    public void Undirected_questions_on_a_directed_graph_use_each_connected_pair_once_and_say_so()
    {
        var result = Ask("digraph G { A -> B [weight=4]; B -> A [weight=1]; B -> C [weight=2]; }", "tree");

        Assert.Equal("Spanning tree, total weight 3: B -- A (1), B -- C (2)", result.Answer);
        Assert.Contains("Graph.CreateUndirected<string, Link>(", result.CSharp, StringComparison.Ordinal);
        Assert.Contains("each connected pair becomes one undirected edge", result.CSharp, StringComparison.Ordinal);
        Assert.Contains("    new(\"B\", \"A\", 1),", result.CSharp, StringComparison.Ordinal);
    }

    [Fact]
    public void Matching_rank_and_coloring_answer_in_one_line()
    {
        Assert.Equal("2 pairs: U1 -- V1, U2 -- V2", Ask("graph G { U1 -- V1; U1 -- V2; U2 -- V2; }", "matching").Answer);
        Assert.StartsWith("Hub ", Ask("digraph G { A -> Hub; B -> Hub; C -> Hub; Hub -> A; }", "rank").Answer, StringComparison.Ordinal);
        Assert.Equal("2 colors: {A, C} {B}", Ask("graph G { A -- B; B -- C; }", "coloring").Answer);
    }

    [Fact]
    public void Communities_answer_with_the_groups_and_their_modularity()
    {
        var result = Ask("graph G { a -- b; b -- c; a -- c; c -- d; d -- e; e -- f; d -- f; }", "communities");

        Assert.Equal("2 communities, modularity 0.357: {a, b, c} {d, e, f}", result.Answer);
        Assert.Equal("communities", result.View);
        Assert.Contains("graph.Louvain()", result.CSharp, StringComparison.Ordinal);
        Assert.Equal("graph run communities --input graph.dot", result.Cli);
        Assert.StartsWith("Louvain: ", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Communities_use_weights_when_the_graph_has_them()
    {
        var result = Ask("graph G { a -- b [weight=10]; b -- c [weight=1]; c -- d [weight=10]; d -- a [weight=1]; }", "communities");

        Assert.StartsWith("2 communities", result.Answer, StringComparison.Ordinal);
        Assert.EndsWith("{a, b} {c, d}", result.Answer, StringComparison.Ordinal);
        Assert.Contains("graph.Louvain(link => link.Weight)", result.CSharp, StringComparison.Ordinal);
        Assert.Equal("graph run communities --input graph.dot --weight-key weight", result.Cli);
    }

    [Fact]
    public void Every_question_answers_every_sample_with_code_and_a_command()
    {
        Assert.Contains(Samples.Default, Samples.Names);
        foreach (var name in Samples.Names)
        {
            var graph = GraphPlayground.Load(Samples.Read(name));
            Assert.Null(graph.Error);
            foreach (var analysis in Analyses.All.Where(analysis => Analyses.WhyUnavailable(analysis, graph) is null))
            {
                var result = Analyses.Run(analysis, graph, null, null);
                Assert.False(string.IsNullOrWhiteSpace(result.Answer), $"{analysis.Key} on {name}");
                Assert.StartsWith("using Net.Code.Graph;", result.CSharp, StringComparison.Ordinal);
                Assert.Contains("graph ", result.Cli, StringComparison.Ordinal);
                Assert.True(result.Verdict?.IsValid ?? true, $"{analysis.Key} on {name}: {result.Verdict?.Detail}");
            }
        }
    }

    [Theory]
    [InlineData("path", "verified: optimal")]
    [InlineData("order", "verified: optimal")]
    [InlineData("components", "verified: optimal")]
    [InlineData("cycles", "verified: optimal")]
    [InlineData("tree", "verified: optimal")]
    [InlineData("matching", "verified: feasible")]
    [InlineData("coloring", "verified: feasible")]
    public void Answers_with_a_checker_carry_its_verdict(string key, string badge)
    {
        var result = Ask(WeightedDot, key, "A", "C");

        Assert.NotNull(result.Verdict);
        Assert.True(result.Verdict.IsValid);
        Assert.Equal(badge, result.Verdict.Label);
    }

    [Theory]
    [InlineData("routes")]
    [InlineData("bfs")]
    [InlineData("weak")]
    [InlineData("rank")]
    [InlineData("communities")]
    public void Answers_without_a_checker_have_no_verdict(string key) =>
        Assert.Null(Ask(WeightedDot, key, "A", "C").Verdict);

    [Fact]
    public void A_cycle_is_a_witnessed_answer()
    {
        var result = Ask("digraph G { A -> B; B -> C; C -> A; }", "order");

        Assert.Equal("verified: witnessed", result.Verdict!.Label);
    }

    [Fact]
    public void An_unreachable_target_is_verified_by_the_full_search()
    {
        var result = Ask("digraph G { A -> B; C; }", "path", "B", "A");

        Assert.True(result.Verdict!.IsValid);
        Assert.Equal("verified: optimal", result.Verdict.Label);
    }

    [Fact]
    public void A_negative_weight_beyond_the_target_is_verified_by_Bellman_Ford()
    {
        var result = Ask("digraph G { A -> B [weight=1]; B -> C [weight=-1]; }", "path", "A", "B");

        Assert.Equal("A -> B (cost 1)", result.Answer);
        Assert.NotEmpty(result.CSharp);
        Assert.Equal("verified: optimal", result.Verdict!.Label);
    }

    [Fact]
    public void A_verdict_that_fails_says_so()
    {
        var verdict = new AnalysisVerdict(IsValid: false, Claim: "optimal", Detail: "The path costs 5, the certified distance is 4.");

        Assert.Equal("not verified", verdict.Label);
    }

    [Fact]
    public void Analysis_keys_are_unique_and_found_by_key()
    {
        Assert.Equal(Analyses.All.Count, Analyses.All.Select(analysis => analysis.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.Same(Analyses.All[3], Analyses.Find(Analyses.All[3].Key));
        Assert.Null(Analyses.Find("nope"));
        Assert.Null(Analyses.Find(null));
    }

    private const string PastedJsonGraph = """
        {
          "graph": {
            "label": "Roads",
            "directed": true,
            "nodes": { "A": {}, "B": { "label": "Bridge" }, "C": {} },
            "edges": [
              { "source": "A", "target": "B", "metadata": { "weight": 2 } },
              { "source": "B", "target": "C", "metadata": { "weight": 2.5 } },
              { "source": "A", "target": "C", "metadata": { "weight": 9 } }
            ]
          }
        }
        """;

    [Fact]
    public void Pasted_json_graph_format_is_read_and_named_graph_json_in_commands()
    {
        var graph = GraphPlayground.Load(PastedJsonGraph);
        var result = Analyses.Run(Analyses.Find("path")!, graph, "A", "C");

        Assert.Null(graph.Error);
        Assert.Equal("graph.json", graph.FileName);
        Assert.Equal("weight", graph.WeightKey);
        Assert.Equal("A -> B -> C (cost 4.5)", result.Answer);
        Assert.Equal("graph run shortest-path --input graph.json --source A --target C", result.Cli);
    }

    [Theory]
    [InlineData("source,target,weight\nA,B,2\nB,C,2.5\nA,C,9\n", "graph.csv")]
    [InlineData("source\ttarget\tweight\nA\tB\t2\nB\tC\t2.5\nA\tC\t9\n", "graph.tsv")]
    public void Pasted_edge_lists_are_read_as_directed_and_named_by_their_delimiter(string text, string fileName)
    {
        var graph = GraphPlayground.Load(text);
        var result = Analyses.Run(Analyses.Find("path")!, graph, "A", "C");

        Assert.Null(graph.Error);
        Assert.Equal(fileName, graph.FileName);
        Assert.True(graph.Document!.IsDirected);
        Assert.Equal(["A", "B", "C"], graph.Vertices);
        Assert.Equal("A -> B -> C (cost 4.5)", result.Answer);
        Assert.Equal($"graph run shortest-path --input {fileName} --source A --target C", result.Cli);
    }

    [Theory]
    [InlineData("office-network", "graph.json")]
    [InlineData("project-references", "graph.csv")]
    public void Samples_include_a_json_graph_format_graph_and_an_edge_list(string name, string fileName)
    {
        var graph = GraphPlayground.Load(Samples.Read(name));

        Assert.Contains(name, Samples.Names);
        Assert.Null(graph.Error);
        Assert.Equal(fileName, graph.FileName);
    }
}
