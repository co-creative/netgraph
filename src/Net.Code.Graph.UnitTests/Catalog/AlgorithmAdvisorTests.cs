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

    [Test]
    public async Task Negative_weights_choose_Bellman_Ford()
    {
        var advice = Advise("shortest-path", "digraph { A -> B [weight=4]; A -> C [weight=5]; C -> B [weight=-2]; }");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo("bellman-ford");
        await Assert.That(advice.Reasons[0]).Contains("negative 'weight'");
        await Assert.That(Rejection(advice, "dijkstra")).StartsWith("Dijkstra requires non-negative weights");
        await Assert.That(advice.Rejected.Select(rejection => rejection.Algorithm)).IsEquivalentTo(["dijkstra", "astar", "bidirectional"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_distance_estimate_on_every_vertex_chooses_A_star()
    {
        var advice = Advise("shortest-path", "digraph { A [h=2]; B [h=0]; A -> B [weight=2]; }", heuristicKey: "h");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo("astar");
        await Assert.That(advice.Reasons[0]).Contains("'h'");
        await Assert.That(Rejection(advice, "dijkstra")).Contains("ignores the distance estimate");
        await Assert.That(Rejection(advice, "bellman-ford")).Contains("negative weights");
    }

    [Test]
    public async Task Non_negative_weights_choose_Dijkstra()
    {
        var advice = Advise("shortest-path", "digraph { A -> B [weight=2]; }");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo("dijkstra");
        await Assert.That(advice.Reasons).HasSingleItem();
        await Assert.That(Rejection(advice, "astar")).Contains("--heuristic-key");
        await Assert.That(Rejection(advice, "bidirectional")).Contains("same distance");
    }

    [Test]
    public async Task A_partial_distance_estimate_keeps_Dijkstra_and_says_why()
    {
        var advice = Advise("shortest-path", "digraph { A [h=2]; A -> B [weight=2]; }", heuristicKey: "h");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo("dijkstra");
        await Assert.That(Rejection(advice, "astar")).Contains("Not every vertex has a number for 'h'");
    }

    [Test]
    public async Task Missing_weights_keep_Dijkstra_and_name_the_weight_option()
    {
        var advice = Advise("shortest-path", "digraph { A -> B; }");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo("dijkstra");
        await Assert.That(advice.Reasons[1]).Contains("--weight-key");
    }

    [Test]
    public async Task A_bipartite_graph_chooses_Hopcroft_Karp()
    {
        var advice = Advise("matching", "graph { A -- x; A -- y; B -- x; }");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo("hopcroft-karp");
        await Assert.That(Rejection(advice, "greedy-maximal")).Contains("maximal, not necessarily maximum");
    }

    [Test]
    public async Task A_triangle_chooses_the_greedy_maximal_matching()
    {
        var advice = Advise("matching", "graph { A -- B; B -- C; C -- A; }");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo("greedy-maximal");
        await Assert.That(advice.Reasons).Contains(reason => reason.Contains("not necessarily maximum", StringComparison.Ordinal));
        await Assert.That(Rejection(advice, "hopcroft-karp")).Contains("bipartite");
    }

    [Test]
    public async Task A_sparse_graph_chooses_Kruskal_and_a_dense_one_Prim()
    {
        var sparse = Advise("spanning-tree", "graph { A -- B; B -- C; C -- D; }");
        var dense = Advise("spanning-tree", "graph { A -- B; A -- C; A -- D; B -- C; B -- D; C -- D; A -- B; A -- C; A -- D; }");

        await Assert.That(sparse.Choice.Algorithm).IsEqualTo("kruskal");
        await Assert.That(sparse.Reasons[0]).Contains("3 edges, at most V·log₂V = 8 for 4 vertices");
        await Assert.That(dense.Choice.Algorithm).IsEqualTo("prim");
        await Assert.That(dense.Reasons[0]).Contains("9 edges, more than V·log₂V = 8");
        await Assert.That(Rejection(dense, "kruskal")).Contains("sparse");
    }

    [Test]
    public async Task A_graph_without_edges_chooses_Kruskal()
    {
        await Assert.That(Advise("spanning-tree", "graph { A; }").Choice.Algorithm).IsEqualTo("kruskal");
    }

    [Test]
    public async Task A_dense_graph_chooses_Floyd_Warshall_and_a_sparse_one_Johnson()
    {
        var dense = Advise("all-pairs", "digraph { A -> B; B -> C; C -> A; }");
        var sparse = Advise("all-pairs", "digraph { A -> B; B -> C; C -> D; D -> E; }");

        await Assert.That(dense.Choice.Algorithm).IsEqualTo("floyd-warshall");
        await Assert.That(dense.Reasons[0]).Contains("density 0.5, at least 0.25");
        await Assert.That(sparse.Choice.Algorithm).IsEqualTo("johnson");
        await Assert.That(sparse.Reasons[0]).Contains("density 0.2, below 0.25");
    }

    [Test]
    public async Task Order_on_a_graph_without_a_cycle_explains_the_edge_direction()
    {
        var advice = Advise("order", "digraph { App -> Lib; Lib -> Core; }");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo("topological-sort");
        await Assert.That(advice.Reasons[0]).Contains("no cycle");
        await Assert.That(advice.Reasons[1]).Contains("read the order backwards");
        await Assert.That(advice.Rejected).IsEmpty();
    }

    [Test]
    public async Task Order_on_a_graph_with_a_cycle_says_no_order_exists()
    {
        var advice = Advise("order", "digraph { A -> B; B -> A; }");

        await Assert.That(advice.Reasons[0]).Contains("no topological order exists");
        await Assert.That(advice.Reasons[0]).Contains("cycle");
    }

    [Test]
    public async Task Components_are_weak_on_both_kinds_of_graph()
    {
        var directed = Advise("components", "digraph { A -> B; }");
        var undirected = Advise("components", "graph { A -- B; }");

        await Assert.That(directed.Choice.Algorithm).IsEqualTo("weak-components");
        await Assert.That(Rejection(directed, "strong-components")).Contains("'cycles'");
        await Assert.That(undirected.Choice.Algorithm).IsEqualTo("weak-components");
        await Assert.That(Rejection(undirected, "strong-components")).Contains("same as the weak ones");
    }

    [Test]
    [Arguments("reachability", "breadth-first", "depth-first")]
    [Arguments("critical-points", "cut-vertices", "bridges")]
    [Arguments("communities", "louvain", "leiden")]
    public async Task Fixed_rules_choose_one_candidate_and_reject_the_others(string key, string chosen, string rejected)
    {
        var advice = Advise(key, "graph { A -- B; }");

        await Assert.That(advice.Choice.Algorithm).IsEqualTo(chosen);
        await Assert.That(Rejection(advice, rejected)).IsNotEmpty();
    }

    [Test]
    public async Task A_question_with_one_candidate_names_its_command()
    {
        var undirected = Advise("coloring", "graph { A -- B; }");
        var directed = Advise("condensation", "digraph { A -> B; }");

        await Assert.That(undirected.Choice.Algorithm).IsEqualTo("greedy-coloring");
        await Assert.That(undirected.Reasons).IsEquivalentTo(["'graph run coloring' is the one command that answers this question."], CollectionOrdering.Matching);
        await Assert.That(directed.Reasons[0]).IsEqualTo("The graph is directed, as this question requires.");
    }

    [Test]
    public async Task Every_question_gets_a_choice_and_a_reason_for_every_other_candidate()
    {
        var facts = Facts("digraph { A -> B [weight=1]; B -> C [weight=2]; }");

        foreach (var question in QuestionCatalog.Default.Questions)
        {
            var advice = AlgorithmAdvisor.Advise(question, facts);
            await Assert.That(advice.Reasons).IsNotEmpty();
            await Assert.That(advice.Rejected.Select(rejection => rejection.Algorithm).Append(advice.Choice.Algorithm).Order(StringComparer.Ordinal)).IsEquivalentTo(question.Candidates.Select(candidate => candidate.Algorithm).Order(StringComparer.Ordinal), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task The_same_facts_give_the_same_advice()
    {
        const string Dot = "digraph { A -> B [weight=-1]; }";

        var first = Advise("shortest-path", Dot);
        var second = Advise("shortest-path", Dot);

        await Assert.That(second.Choice).IsEqualTo(first.Choice);
        await Assert.That(second.Reasons).IsEquivalentTo(first.Reasons, CollectionOrdering.Matching);
        await Assert.That(second.Rejected).IsEquivalentTo(first.Rejected, CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_directed_question_does_not_apply_to_an_undirected_graph()
    {
        var order = QuestionCatalog.Default.Find("order")!;

        await Assert.That(AlgorithmAdvisor.WhyNotApplicable(order, Facts("graph { A -- B; }"))).Contains("applies to directed graphs");
        await Assert.That(AlgorithmAdvisor.WhyNotApplicable(order, Facts("digraph { A -> B; }"))).IsNull();
    }

    [Test]
    public async Task Only_the_facts_a_rule_uses_are_measured()
    {
        var facts = Facts("graph { A -- B; }");

        AlgorithmAdvisor.Advise(QuestionCatalog.Default.Find("matching")!, facts);

        await Assert.That(facts.Measured.IsBipartite).IsTrue();
        await Assert.That(facts.Measured.HasNegativeWeights).IsNull();
        await Assert.That(facts.Measured.Density).IsNull();
    }
}
