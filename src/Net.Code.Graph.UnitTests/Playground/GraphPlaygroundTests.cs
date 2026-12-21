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

    [Test]
    public async Task Load_renders_a_view_and_infers_the_weight_key()
    {
        var graph = GraphPlayground.Load(WeightedDot);

        await Assert.That(graph.Error).IsNull();
        await Assert.That(graph.WeightKey).IsEqualTo("weight");
        await Assert.That(graph.FileName).IsEqualTo("graph.dot");
        await Assert.That(graph.Vertices).IsEquivalentTo(["A", "B", "C"], CollectionOrdering.Matching);
        await Assert.That(graph.Html.TrimStart()).StartsWith("<!DOCTYPE html>", StringComparison.OrdinalIgnoreCase);
        await Assert.That(graph.Html).Contains("<title>Roads</title>");
    }

    [Test]
    public async Task Load_counts_steps_when_an_edge_has_no_weight()
    {
        var graph = GraphPlayground.Load("graph G { A -- B [weight=1]; B -- C; }");

        await Assert.That(graph.Error).IsNull();
        await Assert.That(graph.WeightKey).IsNull();
    }

    [Test]
    [Arguments("digraph G { A -> ")]
    [Arguments("this is not a graph")]
    public async Task Load_reports_unreadable_text_without_throwing(string text)
    {
        var graph = GraphPlayground.Load(text);

        await Assert.That(string.IsNullOrWhiteSpace(graph.Error)).IsFalse();
        await Assert.That(graph.Document).IsNull();
        await Assert.That(graph.Html).IsEmpty();
        await Assert.That(graph.Vertices).IsEmpty();
        foreach (var analysis in Analyses.All)
        {
            await Assert.That(Analyses.WhyUnavailable(analysis, graph)).IsNotNull();
        }
    }

    [Test]
    public async Task Shortest_path_uses_weights_when_the_graph_has_them()
    {
        var result = Ask(WeightedDot, "path", "A", "C");

        await Assert.That(result.Answer).IsEqualTo("A -> B -> C (cost 4.5)");
        await Assert.That((result.From, result.To)).IsEqualTo(("A", "C"));
        await Assert.That(result.Cli).IsEqualTo("graph run shortest-path --input graph.dot --source A --target C");
    }

    [Test]
    public async Task Alternative_routes_list_the_cheapest_paths_in_order()
    {
        var result = Ask("graph G { A -- B; B -- C; A -- D; D -- C; A -- E; E -- F; F -- C; A -- G; G -- H; H -- I; I -- C; }", "routes", "A", "C");

        await Assert.That(result.Answer).IsEqualTo(string.Join(Environment.NewLine, "1. A -> B -> C (cost 2)", "2. A -> D -> C (cost 2)", "3. A -> E -> F -> C (cost 3)"));
        await Assert.That(result.Cli).IsEqualTo("graph run k-shortest-paths --input graph.dot --source A --target C --k 3");
        await Assert.That(result.CSharp).Contains("graph.KShortestPaths(\"A\", \"C\", 3)");
    }

    [Test]
    public async Task Alternative_routes_say_when_there_is_none()
    {
        var result = Ask("digraph G { A -> B; }", "routes", "B", "A");

        await Assert.That(result.Answer).IsEqualTo("There is no path from B to A along the edge directions.");
        await Assert.That(result.CSharp).Contains("Console.WriteLine(\"No path\");");
    }

    [Test]
    public async Task Shortest_path_counts_steps_in_an_unweighted_graph() =>
        await Assert.That(Ask("graph G { A -- B; B -- C; A -- D; D -- C; }", "path", "A", "C").Answer).IsEqualTo("A -> B -> C (cost 2)");

    [Test]
    public async Task Shortest_path_says_when_there_is_none() =>
        await Assert.That(Ask("digraph G { A -> B; C; }", "path", "B", "A").Answer).IsEqualTo("There is no path from B to A along the edge directions.");

    [Test]
    public async Task Shortest_path_with_a_negative_weight_uses_Bellman_Ford_and_says_why()
    {
        var result = Ask("digraph G { A -> B [weight=-1]; }", "path", "A", "B");

        await Assert.That(result.Answer).IsEqualTo("A -> B (cost -1)");
        await Assert.That(result.Reason).StartsWith("Bellman–Ford: An edge has a negative 'weight'");
        await Assert.That(result.Cli).IsEqualTo("graph run shortest-path --input graph.dot --source A --target B --algorithm bellman-ford");
        await Assert.That(result.CSharp).Contains("graph.BellmanFord(\"A\", link => link.Weight)");
        await Assert.That(result.Verdict!.Label).IsEqualTo("verified: optimal");
    }

    [Test]
    public async Task Shortest_path_reports_a_negative_cycle()
    {
        var result = Ask("digraph G { A -> B [weight=1]; B -> A [weight=-2]; B -> C [weight=1]; }", "path", "A", "C");

        await Assert.That(result.Answer).StartsWith("There is no shortest path: the negative cycle ");
        await Assert.That(result.Answer).Contains("A -> B -> A");
        await Assert.That(result.Verdict!.IsValid).IsTrue();
    }

    [Test]
    public async Task Shortest_path_on_an_undirected_graph_with_a_negative_weight_explains_the_cycle()
    {
        var result = Ask("graph G { A -- B [weight=-1]; }", "path", "A", "B");

        await Assert.That(result.Answer).Contains("negative cycle");
        await Assert.That(result.CSharp).IsEmpty();
        await Assert.That(result.Reason).StartsWith("Bellman–Ford: ");
    }

    [Test]
    public async Task Shortest_path_with_non_negative_weights_names_Dijkstra()
    {
        await Assert.That(Ask(WeightedDot, "path", "A", "C").Reason).StartsWith("Dijkstra: No edge has a negative 'weight'");
        await Assert.That(Ask("digraph G { A -> B; }", "path", "A", "B").Reason).IsNull();
    }

    [Test]
    public async Task Matching_is_maximum_on_a_bipartite_graph_and_maximal_otherwise()
    {
        var bipartite = Ask("graph G { U1 -- V1; U1 -- V2; U2 -- V1; }", "matching");
        var triangle = Ask("graph G { A -- B; B -- C; C -- A; }", "matching");

        await Assert.That(bipartite.Answer).IsEqualTo("2 pairs: U1 -- V2, U2 -- V1");
        await Assert.That(bipartite.Reason).StartsWith("Hopcroft–Karp: The graph is bipartite");
        await Assert.That(bipartite.Verdict!.Label).IsEqualTo("verified: optimal");
        await Assert.That(bipartite.Cli).IsEqualTo("graph run bipartite-matching --input graph.dot");
        await Assert.That(triangle.Reason).StartsWith("Greedy maximal matching: The graph is not bipartite");
        await Assert.That(triangle.Cli).IsEqualTo("graph run maximal-matching --input graph.dot");
    }

    [Test]
    public async Task A_dense_graph_gets_Prim_and_a_sparse_one_Kruskal()
    {
        var dense = Ask("graph G { A -- B; A -- C; B -- C; A -- B; B -- C; A -- C; }", "tree");
        var sparse = Ask("graph G { A -- B; B -- C; }", "tree");

        await Assert.That(dense.Reason).StartsWith("Prim: ");
        await Assert.That(dense.CSharp).Contains("graph.PrimMinimumSpanningForest(");
        await Assert.That(sparse.Reason).StartsWith("Kruskal: ");
    }

    [Test]
    public async Task Questions_with_one_algorithm_have_no_reason_line()
    {
        await Assert.That(Ask(WeightedDot, "order").Reason).IsNull();
        await Assert.That(Ask(WeightedDot, "rank").Reason).IsNull();
        await Assert.That(Ask(WeightedDot, "weak").Reason).IsNull();
    }

    [Test]
    public async Task Questions_take_their_keys_titles_and_inputs_from_the_catalogue()
    {
        foreach (var analysis in Analyses.All)
        {
            var question = Net.Code.Graph.Tool.Catalog.QuestionCatalog.Default.FindByPlaygroundAsk(analysis.Key)!;
            await Assert.That(analysis.Title).IsEqualTo(question.Title);
            await Assert.That(analysis.DirectedOnly).IsEqualTo(question.AppliesTo == "directed");
        }
        await Assert.That(Analyses.Find("path")!.Input).IsEqualTo(AnalysisInput.FromTo);
        await Assert.That(Analyses.Find("bfs")!.Input).IsEqualTo(AnalysisInput.From);
        await Assert.That(Analyses.Find("order")!.Input).IsEqualTo(AnalysisInput.None);
    }

    [Test]
    public async Task Questions_without_vertices_default_to_the_first_and_last_vertex()
    {
        var result = Ask(WeightedDot, "path");

        await Assert.That((result.From, result.To)).IsEqualTo(("A", "C"));
    }

    [Test]
    public async Task CSharp_for_a_weighted_graph_uses_a_record_edge_and_the_weight()
    {
        var code = Ask(WeightedDot, "path", "A", "C").CSharp;

        await Assert.That(code).Contains("var graph = Graph.CreateDirected<string, Link>(");
        await Assert.That(code).Contains("    new(\"B\", \"C\", 2.5),");
        await Assert.That(code).Contains("var path = graph.ShortestPath(\"A\", \"C\", link => link.Weight);");
        await Assert.That(code).Contains("record Link(string Source, string Target, double Weight) : IEdge<string>;");
        await Assert.That(code).DoesNotContain("\r");
    }

    [Test]
    public async Task CSharp_for_an_unweighted_undirected_graph_uses_default_edges_and_adds_isolated_vertices()
    {
        var code = Ask("graph G { A -- \"say \\\"hi\\\"\"; Lonely; }", "path", "A", "Lonely").CSharp;

        await Assert.That(code).Contains("var graph = Graph.CreateUndirected<string>(");
        await Assert.That(code).Contains("    new(\"A\", \"say \\\"hi\\\"\"),");
        await Assert.That(code).Contains("graph.AddVertex(\"Lonely\");");
        await Assert.That(code).DoesNotContain("Link");
    }

    [Test]
    [Arguments("graph.graphml", """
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
    [Arguments("graph.gml", """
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
    public async Task GraphML_and_GML_are_detected_from_the_text_alone(string fileName, string text)
    {
        var graph = GraphPlayground.Load(text);
        var result = Analyses.Run(Analyses.Default, graph, "A", "C");

        await Assert.That(graph.Error).IsNull();
        await Assert.That(graph.Document!.IsDirected).IsTrue();
        await Assert.That(graph.FileName).IsEqualTo(fileName);
        await Assert.That(result.Answer).IsEqualTo("A -> B -> C (cost 3)");
        await Assert.That(result.Cli).Contains("--input " + fileName);
    }

    [Test]
    public async Task Traversals_list_the_visit_order_and_say_what_they_cannot_reach()
    {
        const string text = "digraph G { A -> B; A -> C; B -> D; E; }";

        await Assert.That(Ask(text, "bfs", "A").Answer).IsEqualTo($"A -> B -> C -> D{Environment.NewLine}1 vertex cannot be reached from A.");
        await Assert.That(Ask(text, "dfs", "A").Answer).StartsWith("A -> B -> D -> C");
        await Assert.That(Ask(text, "dfs", "A").Cli).IsEqualTo("graph run traversal --input graph.dot --start A --strategy dfs");
        await Assert.That(Ask(text, "bfs", "A").To).IsNull();
    }

    [Test]
    public async Task Topological_order_lists_the_order_or_names_the_cycle()
    {
        await Assert.That(Ask("digraph G { Build -> Test; Test -> Ship; }", "order").Answer).IsEqualTo("Build -> Test -> Ship");
        await Assert.That(Ask("digraph G { A -> B; B -> A; }", "order").Answer).StartsWith("There is no order:");
        await Assert.That(Ask("digraph G { A -> B; }", "order").View).IsEqualTo("layers");
    }

    [Test]
    [Arguments("order")]
    [Arguments("cycles")]
    public async Task Directed_only_questions_explain_why_they_do_not_apply_to_undirected_graphs(string key)
    {
        var graph = GraphPlayground.Load("graph G { A -- B; }");

        await Assert.That(Analyses.WhyUnavailable(Analyses.Find(key)!, graph)).IsNotNull();
        await Assert.That(Analyses.Run(Analyses.Find(key)!, graph, null, null).CSharp).IsEmpty();
    }

    [Test]
    public async Task Components_work_for_directed_and_undirected_graphs()
    {
        await Assert.That(Ask("digraph G { A -> B; D -> C; }", "components").Answer).IsEqualTo("2 components: {A, B} {D, C}");
        var undirected = Ask("graph G { A -- B; C; }", "components");
        await Assert.That(undirected.Answer).IsEqualTo("2 components: {A, B} {C}");
        await Assert.That(undirected.CSharp).Contains("Graph.CreateUndirected<string>(");
        await Assert.That(undirected.CSharp).Contains("graph.ConnectedComponents()");
    }

    [Test]
    public async Task Cycles_report_only_the_strong_components_that_contain_one()
    {
        await Assert.That(Ask("digraph G { A -> B; B -> C; C -> A; C -> D; }", "cycles").Answer).IsEqualTo("1 strong component contains a cycle: {A, B, C}");
        await Assert.That(Ask("digraph G { A -> B; }", "cycles").Answer).StartsWith("The graph has no cycles");
    }

    [Test]
    public async Task Weak_points_list_cut_vertices_and_bridges()
    {
        var result = Ask(Samples.Read("cut-vertex-bridge"), "weak");

        await Assert.That(result.Answer).IsEqualTo("Cut vertices B, C, E; bridges A -- B, B -- C, C -- D, C -- E, E -- F.");
        await Assert.That(result.View).IsEqualTo("weak");
        await Assert.That(result.Cli).Contains("graph run bridges --input graph.dot");
    }

    [Test]
    public async Task Undirected_questions_on_a_directed_graph_use_each_connected_pair_once_and_say_so()
    {
        var result = Ask("digraph G { A -> B [weight=4]; B -> A [weight=1]; B -> C [weight=2]; }", "tree");

        await Assert.That(result.Answer).IsEqualTo("Spanning tree, total weight 3: B -- A (1), B -- C (2)");
        await Assert.That(result.CSharp).Contains("Graph.CreateUndirected<string, Link>(");
        await Assert.That(result.CSharp).Contains("each connected pair becomes one undirected edge");
        await Assert.That(result.CSharp).Contains("    new(\"B\", \"A\", 1),");
    }

    [Test]
    public async Task Matching_rank_and_coloring_answer_in_one_line()
    {
        await Assert.That(Ask("graph G { U1 -- V1; U1 -- V2; U2 -- V2; }", "matching").Answer).IsEqualTo("2 pairs: U1 -- V1, U2 -- V2");
        await Assert.That(Ask("digraph G { A -> Hub; B -> Hub; C -> Hub; Hub -> A; }", "rank").Answer).StartsWith("Hub ");
        await Assert.That(Ask("graph G { A -- B; B -- C; }", "coloring").Answer).IsEqualTo("2 colors: {A, C} {B}");
    }

    [Test]
    public async Task Communities_answer_with_the_groups_and_their_modularity()
    {
        var result = Ask("graph G { a -- b; b -- c; a -- c; c -- d; d -- e; e -- f; d -- f; }", "communities");

        await Assert.That(result.Answer).IsEqualTo("2 communities, modularity 0.357: {a, b, c} {d, e, f}");
        await Assert.That(result.View).IsEqualTo("communities");
        await Assert.That(result.CSharp).Contains("graph.Louvain()");
        await Assert.That(result.Cli).IsEqualTo("graph run communities --input graph.dot");
        await Assert.That(result.Reason).StartsWith("Louvain: ");
    }

    [Test]
    public async Task Communities_use_weights_when_the_graph_has_them()
    {
        var result = Ask("graph G { a -- b [weight=10]; b -- c [weight=1]; c -- d [weight=10]; d -- a [weight=1]; }", "communities");

        await Assert.That(result.Answer).StartsWith("2 communities");
        await Assert.That(result.Answer).EndsWith("{a, b} {c, d}");
        await Assert.That(result.CSharp).Contains("graph.Louvain(link => link.Weight)");
        await Assert.That(result.Cli).IsEqualTo("graph run communities --input graph.dot --weight-key weight");
    }

    [Test]
    public async Task Every_question_answers_every_sample_with_code_and_a_command()
    {
        await Assert.That(Samples.Names).Contains(Samples.Default);
        foreach (var name in Samples.Names)
        {
            var graph = GraphPlayground.Load(Samples.Read(name));
            await Assert.That(graph.Error).IsNull();
            foreach (var analysis in Analyses.All.Where(analysis => Analyses.WhyUnavailable(analysis, graph) is null))
            {
                var result = Analyses.Run(analysis, graph, null, null);
                await Assert.That(string.IsNullOrWhiteSpace(result.Answer)).IsFalse().Because($"{analysis.Key} on {name}");
                await Assert.That(result.CSharp).StartsWith("using Net.Code.Graph;");
                await Assert.That(result.Cli).Contains("graph ");
                await Assert.That(result.Verdict?.IsValid ?? true).IsTrue().Because($"{analysis.Key} on {name}: {result.Verdict?.Detail}");
            }
        }
    }

    [Test]
    [Arguments("path", "verified: optimal")]
    [Arguments("order", "verified: optimal")]
    [Arguments("components", "verified: optimal")]
    [Arguments("cycles", "verified: optimal")]
    [Arguments("tree", "verified: optimal")]
    [Arguments("matching", "verified: feasible")]
    [Arguments("coloring", "verified: feasible")]
    public async Task Answers_with_a_checker_carry_its_verdict(string key, string badge)
    {
        var result = Ask(WeightedDot, key, "A", "C");

        await Assert.That(result.Verdict).IsNotNull();
        await Assert.That(result.Verdict.IsValid).IsTrue();
        await Assert.That(result.Verdict.Label).IsEqualTo(badge);
    }

    [Test]
    [Arguments("routes")]
    [Arguments("bfs")]
    [Arguments("weak")]
    [Arguments("rank")]
    [Arguments("communities")]
    public async Task Answers_without_a_checker_have_no_verdict(string key) =>
        await Assert.That(Ask(WeightedDot, key, "A", "C").Verdict).IsNull();

    [Test]
    public async Task A_cycle_is_a_witnessed_answer()
    {
        var result = Ask("digraph G { A -> B; B -> C; C -> A; }", "order");

        await Assert.That(result.Verdict!.Label).IsEqualTo("verified: witnessed");
    }

    [Test]
    public async Task An_unreachable_target_is_verified_by_the_full_search()
    {
        var result = Ask("digraph G { A -> B; C; }", "path", "B", "A");

        await Assert.That(result.Verdict!.IsValid).IsTrue();
        await Assert.That(result.Verdict.Label).IsEqualTo("verified: optimal");
    }

    [Test]
    public async Task A_negative_weight_beyond_the_target_is_verified_by_Bellman_Ford()
    {
        var result = Ask("digraph G { A -> B [weight=1]; B -> C [weight=-1]; }", "path", "A", "B");

        await Assert.That(result.Answer).IsEqualTo("A -> B (cost 1)");
        await Assert.That(result.CSharp).IsNotEmpty();
        await Assert.That(result.Verdict!.Label).IsEqualTo("verified: optimal");
    }

    [Test]
    public async Task A_verdict_that_fails_says_so()
    {
        var verdict = new AnalysisVerdict(IsValid: false, Claim: "optimal", Detail: "The path costs 5, the certified distance is 4.");

        await Assert.That(verdict.Label).IsEqualTo("not verified");
    }

    [Test]
    public async Task Analysis_keys_are_unique_and_found_by_key()
    {
        await Assert.That(Analyses.All.Select(analysis => analysis.Key).Distinct(StringComparer.Ordinal).Count()).IsEqualTo(Analyses.All.Count);
        await Assert.That(Analyses.Find(Analyses.All[3].Key)).IsSameReferenceAs(Analyses.All[3]);
        await Assert.That(Analyses.Find("nope")).IsNull();
        await Assert.That(Analyses.Find(null)).IsNull();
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

    [Test]
    public async Task Pasted_json_graph_format_is_read_and_named_graph_json_in_commands()
    {
        var graph = GraphPlayground.Load(PastedJsonGraph);
        var result = Analyses.Run(Analyses.Find("path")!, graph, "A", "C");

        await Assert.That(graph.Error).IsNull();
        await Assert.That(graph.FileName).IsEqualTo("graph.json");
        await Assert.That(graph.WeightKey).IsEqualTo("weight");
        await Assert.That(result.Answer).IsEqualTo("A -> B -> C (cost 4.5)");
        await Assert.That(result.Cli).IsEqualTo("graph run shortest-path --input graph.json --source A --target C");
    }

    [Test]
    [Arguments("source,target,weight\nA,B,2\nB,C,2.5\nA,C,9\n", "graph.csv")]
    [Arguments("source\ttarget\tweight\nA\tB\t2\nB\tC\t2.5\nA\tC\t9\n", "graph.tsv")]
    public async Task Pasted_edge_lists_are_read_as_directed_and_named_by_their_delimiter(string text, string fileName)
    {
        var graph = GraphPlayground.Load(text);
        var result = Analyses.Run(Analyses.Find("path")!, graph, "A", "C");

        await Assert.That(graph.Error).IsNull();
        await Assert.That(graph.FileName).IsEqualTo(fileName);
        await Assert.That(graph.Document!.IsDirected).IsTrue();
        await Assert.That(graph.Vertices).IsEquivalentTo(["A", "B", "C"], CollectionOrdering.Matching);
        await Assert.That(result.Answer).IsEqualTo("A -> B -> C (cost 4.5)");
        await Assert.That(result.Cli).IsEqualTo($"graph run shortest-path --input {fileName} --source A --target C");
    }

    [Test]
    [Arguments("office-network", "graph.json")]
    [Arguments("project-references", "graph.csv")]
    public async Task Samples_include_a_json_graph_format_graph_and_an_edge_list(string name, string fileName)
    {
        var graph = GraphPlayground.Load(Samples.Read(name));

        await Assert.That(Samples.Names).Contains(name);
        await Assert.That(graph.Error).IsNull();
        await Assert.That(graph.FileName).IsEqualTo(fileName);
    }
}
