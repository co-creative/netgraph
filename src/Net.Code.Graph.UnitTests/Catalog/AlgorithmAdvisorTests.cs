using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.UnitTests.Catalog;

/// <summary>The advisor's rules: every branch, its reasons, and a reason for every candidate it rejects.</summary>
public sealed class AlgorithmAdvisorTests
{
    private static Advice Advise(string key, string dot, string weightKey = "weight", string? heuristicKey = null) =>
        AlgorithmAdvisor.Advise(QuestionCatalog.Default.Find(key)!, Facts(dot, weightKey, heuristicKey));

    private static GraphFacts Facts(string dot, string weightKey = "weight", string? heuristicKey = null) =>
        new(GraphReader.Read(dot, GraphFormat.Dot), weightKey, heuristicKey);

    private static string Rejection(Advice advice, string algorithm) =>
        advice.Rejected.Single(rejection => rejection.Algorithm == algorithm).Reason;

    [Fact]
    public void Negative_weights_choose_Bellman_Ford()
    {
        var advice = Advise("shortest-path", "digraph { A -> B [weight=4]; A -> C [weight=5]; C -> B [weight=-2]; }");

        Assert.Equal("bellman-ford", advice.Choice.Algorithm);
        Assert.Contains("negative 'weight'", advice.Reasons[0], StringComparison.Ordinal);
        Assert.StartsWith("Dijkstra requires non-negative weights", Rejection(advice, "dijkstra"), StringComparison.Ordinal);
        Assert.Equal(["dijkstra", "astar", "bidirectional"], advice.Rejected.Select(rejection => rejection.Algorithm));
    }

    [Fact]
    public void A_distance_estimate_on_every_vertex_chooses_A_star()
    {
        var advice = Advise("shortest-path", "digraph { A [h=2]; B [h=0]; A -> B [weight=2]; }", heuristicKey: "h");

        Assert.Equal("astar", advice.Choice.Algorithm);
        Assert.Contains("'h'", advice.Reasons[0], StringComparison.Ordinal);
        Assert.Contains("ignores the distance estimate", Rejection(advice, "dijkstra"), StringComparison.Ordinal);
        Assert.Contains("negative weights", Rejection(advice, "bellman-ford"), StringComparison.Ordinal);
    }

    [Fact]
    public void Non_negative_weights_choose_Dijkstra()
    {
        var advice = Advise("shortest-path", "digraph { A -> B [weight=2]; }");

        Assert.Equal("dijkstra", advice.Choice.Algorithm);
        Assert.Single(advice.Reasons);
        Assert.Contains("--heuristic-key", Rejection(advice, "astar"), StringComparison.Ordinal);
        Assert.Contains("same distance", Rejection(advice, "bidirectional"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_partial_distance_estimate_keeps_Dijkstra_and_says_why()
    {
        var advice = Advise("shortest-path", "digraph { A [h=2]; A -> B [weight=2]; }", heuristicKey: "h");

        Assert.Equal("dijkstra", advice.Choice.Algorithm);
        Assert.Contains("Not every vertex has a number for 'h'", Rejection(advice, "astar"), StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_weights_keep_Dijkstra_and_name_the_weight_option()
    {
        var advice = Advise("shortest-path", "digraph { A -> B; }");

        Assert.Equal("dijkstra", advice.Choice.Algorithm);
        Assert.Contains("--weight-key", advice.Reasons[1], StringComparison.Ordinal);
    }

    [Fact]
    public void A_bipartite_graph_chooses_Hopcroft_Karp()
    {
        var advice = Advise("matching", "graph { A -- x; A -- y; B -- x; }");

        Assert.Equal("hopcroft-karp", advice.Choice.Algorithm);
        Assert.Contains("maximal, not necessarily maximum", Rejection(advice, "greedy-maximal"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_triangle_chooses_the_greedy_maximal_matching()
    {
        var advice = Advise("matching", "graph { A -- B; B -- C; C -- A; }");

        Assert.Equal("greedy-maximal", advice.Choice.Algorithm);
        Assert.Contains(advice.Reasons, reason => reason.Contains("not necessarily maximum", StringComparison.Ordinal));
        Assert.Contains("bipartite", Rejection(advice, "hopcroft-karp"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_sparse_graph_chooses_Kruskal_and_a_dense_one_Prim()
    {
        var sparse = Advise("spanning-tree", "graph { A -- B; B -- C; C -- D; }");
        var dense = Advise("spanning-tree", "graph { A -- B; A -- C; A -- D; B -- C; B -- D; C -- D; A -- B; A -- C; A -- D; }");

        Assert.Equal("kruskal", sparse.Choice.Algorithm);
        Assert.Contains("3 edges, at most V·log₂V = 8 for 4 vertices", sparse.Reasons[0], StringComparison.Ordinal);
        Assert.Equal("prim", dense.Choice.Algorithm);
        Assert.Contains("9 edges, more than V·log₂V = 8", dense.Reasons[0], StringComparison.Ordinal);
        Assert.Contains("sparse", Rejection(dense, "kruskal"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_graph_without_edges_chooses_Kruskal()
    {
        Assert.Equal("kruskal", Advise("spanning-tree", "graph { A; }").Choice.Algorithm);
    }

    [Fact]
    public void A_dense_graph_chooses_Floyd_Warshall_and_a_sparse_one_Johnson()
    {
        var dense = Advise("all-pairs", "digraph { A -> B; B -> C; C -> A; }");
        var sparse = Advise("all-pairs", "digraph { A -> B; B -> C; C -> D; D -> E; }");

        Assert.Equal("floyd-warshall", dense.Choice.Algorithm);
        Assert.Contains("density 0.5, at least 0.25", dense.Reasons[0], StringComparison.Ordinal);
        Assert.Equal("johnson", sparse.Choice.Algorithm);
        Assert.Contains("density 0.2, below 0.25", sparse.Reasons[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Order_on_a_graph_without_a_cycle_explains_the_edge_direction()
    {
        var advice = Advise("order", "digraph { App -> Lib; Lib -> Core; }");

        Assert.Equal("topological-sort", advice.Choice.Algorithm);
        Assert.Contains("no cycle", advice.Reasons[0], StringComparison.Ordinal);
        Assert.Contains("read the order backwards", advice.Reasons[1], StringComparison.Ordinal);
        Assert.Empty(advice.Rejected);
    }

    [Fact]
    public void Order_on_a_graph_with_a_cycle_says_no_order_exists()
    {
        var advice = Advise("order", "digraph { A -> B; B -> A; }");

        Assert.Contains("no topological order exists", advice.Reasons[0], StringComparison.Ordinal);
        Assert.Contains("cycle", advice.Reasons[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Components_are_weak_on_both_kinds_of_graph()
    {
        var directed = Advise("components", "digraph { A -> B; }");
        var undirected = Advise("components", "graph { A -- B; }");

        Assert.Equal("weak-components", directed.Choice.Algorithm);
        Assert.Contains("'cycles'", Rejection(directed, "strong-components"), StringComparison.Ordinal);
        Assert.Equal("weak-components", undirected.Choice.Algorithm);
        Assert.Contains("same as the weak ones", Rejection(undirected, "strong-components"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("reachability", "breadth-first", "depth-first")]
    [InlineData("critical-points", "cut-vertices", "bridges")]
    [InlineData("communities", "leiden", "louvain")]
    public void Fixed_rules_choose_one_candidate_and_reject_the_others(string key, string chosen, string rejected)
    {
        var advice = Advise(key, "graph { A -- B; }");

        Assert.Equal(chosen, advice.Choice.Algorithm);
        Assert.NotEmpty(Rejection(advice, rejected));
    }

    [Fact]
    public void A_question_with_one_candidate_names_its_command()
    {
        var undirected = Advise("coloring", "graph { A -- B; }");
        var directed = Advise("condensation", "digraph { A -> B; }");

        Assert.Equal("greedy-coloring", undirected.Choice.Algorithm);
        Assert.Equal(["'graph run coloring' is the one command that answers this question."], undirected.Reasons);
        Assert.Equal("The graph is directed, as this question requires.", directed.Reasons[0]);
    }

    [Fact]
    public void Every_question_gets_a_choice_and_a_reason_for_every_other_candidate()
    {
        var facts = Facts("digraph { A -> B [weight=1]; B -> C [weight=2]; }");

        Assert.All(QuestionCatalog.Default.Questions, question =>
        {
            var advice = AlgorithmAdvisor.Advise(question, facts);
            Assert.NotEmpty(advice.Reasons);
            Assert.Equal(
                question.Candidates.Select(candidate => candidate.Algorithm).Order(StringComparer.Ordinal),
                advice.Rejected.Select(rejection => rejection.Algorithm).Append(advice.Choice.Algorithm).Order(StringComparer.Ordinal));
        });
    }

    [Fact]
    public void The_same_facts_give_the_same_advice()
    {
        const string Dot = "digraph { A -> B [weight=-1]; }";

        var first = Advise("shortest-path", Dot);
        var second = Advise("shortest-path", Dot);

        Assert.Equal(first.Choice, second.Choice);
        Assert.Equal(first.Reasons, second.Reasons);
        Assert.Equal(first.Rejected, second.Rejected);
    }

    [Fact]
    public void A_directed_question_does_not_apply_to_an_undirected_graph()
    {
        var order = QuestionCatalog.Default.Find("order")!;

        Assert.Contains("applies to directed graphs", AlgorithmAdvisor.WhyNotApplicable(order, Facts("graph { A -- B; }")), StringComparison.Ordinal);
        Assert.Null(AlgorithmAdvisor.WhyNotApplicable(order, Facts("digraph { A -> B; }")));
    }

    [Fact]
    public void Only_the_facts_a_rule_uses_are_measured()
    {
        var facts = Facts("graph { A -- B; }");

        AlgorithmAdvisor.Advise(QuestionCatalog.Default.Find("matching")!, facts);

        Assert.True(facts.Measured.IsBipartite);
        Assert.Null(facts.Measured.HasNegativeWeights);
        Assert.Null(facts.Measured.Density);
    }
}
