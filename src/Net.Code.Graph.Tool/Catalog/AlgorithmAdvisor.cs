using System.Globalization;

namespace Net.Code.Graph.Tool.Catalog;

/// <summary>
/// Chooses the candidate that answers a question on a graph, by fixed rules on the graph's facts, and says why. The same
/// facts always give the same choice. Reasons cite facts and rules, never speed.
/// </summary>
internal static class AlgorithmAdvisor
{
    /// <summary>The density from which all-pairs shortest paths use Floyd–Warshall instead of Johnson.</summary>
    private const double DenseAllPairsDensity = 0.25;

    /// <summary>Says why a question does not apply to a graph.</summary>
    /// <returns>The reason, or <see langword="null"/> when the question applies.</returns>
    public static string? WhyNotApplicable(Question question, GraphFacts facts)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(facts);
        return (question.AppliesTo, facts.Directed) switch
        {
            ("directed", false) => $"The question '{question.Key}' applies to directed graphs, and the graph is undirected.",
            ("undirected", true) => $"The question '{question.Key}' applies to undirected graphs, and the graph is directed.",
            _ => null,
        };
    }

    /// <summary>Chooses the candidate that answers <paramref name="question"/> on the graph <paramref name="facts"/> describes.</summary>
    /// <exception cref="InvalidOperationException">The question has several candidates and no rule to choose between them.</exception>
    public static Advice Advise(Question question, GraphFacts facts)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(facts);
        var rule = new Rule(question);
        switch (question.Key)
        {
            case "shortest-path":
                ShortestPath(rule, facts);
                break;
            case "matching":
                Matching(rule, facts);
                break;
            case "spanning-tree":
                SpanningTree(rule, facts);
                break;
            case "all-pairs":
                AllPairs(rule, facts);
                break;
            case "order":
                Order(rule, facts);
                break;
            case "components":
                Components(rule, facts);
                break;
            case "reachability":
                rule.Choose("breadth-first", "Breadth-first search lists the reachable vertices by their distance in edges from the start.");
                rule.Reject("depth-first", "Depth-first search reaches the same vertices in another order; the question 'depth-first-order' asks for that order.");
                break;
            case "critical-points":
                rule.Choose("cut-vertices", "Cut vertices are the single sites whose failure splits the graph; 'graph run bridges' lists the single links.");
                rule.Reject("bridges", "Bridges answer the same question for links instead of sites; run it as well when links can fail.");
                break;
            case "communities":
                rule.Choose("louvain", "Louvain maximizes modularity, and it is the method of 'graph run communities' and of the graph view's Communities view, so their answers agree.");
                rule.Reject("leiden", "Leiden refines each community so that it is connected; ask for it with 'graph run communities --algorithm leiden' when a community must not fall apart.");
                rule.Reject("label-propagation", "Label propagation does not maximize modularity, and its result depends on the seed.");
                break;
            default:
                OnlyCandidate(rule, facts);
                break;
        }

        return rule.Advice();
    }

    /// <summary>Bellman–Ford for negative weights, A* with a distance estimate on every vertex, and Dijkstra otherwise.</summary>
    private static void ShortestPath(Rule rule, GraphFacts facts)
    {
        var weight = facts.WeightKey;
        var heuristic = facts.HeuristicKey;
        if (facts.HasNegativeWeights)
        {
            var negative = $"an edge has a negative '{weight}'";
            rule.Choose("bellman-ford", $"An edge has a negative '{weight}', and Bellman–Ford allows negative weights and reports a negative cycle when there is one.");
            rule.Reject("dijkstra", $"Dijkstra requires non-negative weights, and {negative}.");
            rule.Reject("astar", $"A* requires non-negative weights, and {negative}.");
            rule.Reject("bidirectional", $"Bidirectional search requires non-negative weights, and {negative}.");
            return;
        }

        var bellmanFord = $"Bellman–Ford is for negative weights, and no edge has a negative '{weight}'.";
        if (facts.HasHeuristic)
        {
            rule.Choose(
                "astar",
                $"No edge has a negative '{weight}', and every vertex has a number for '{heuristic}', so A* uses it as the distance estimate; the estimate must not overestimate the remaining distance.");
            rule.Reject("dijkstra", $"Dijkstra ignores the distance estimate in '{heuristic}'.");
            rule.Reject("bellman-ford", bellmanFord);
            rule.Reject("bidirectional", $"Bidirectional search ignores the distance estimate in '{heuristic}'.");
            return;
        }

        rule.Choose("dijkstra", $"No edge has a negative '{weight}', so Dijkstra finds the shortest path.");
        if (!facts.Weighted)
        {
            rule.Because($"Not every edge has a number for '{weight}', and the run needs one on every edge; name the weight attribute with --weight-key.");
        }

        rule.Reject("bellman-ford", bellmanFord);
        rule.Reject("astar", heuristic is null
            ? "A* needs a distance estimate on every vertex, named with --heuristic-key."
            : $"Not every vertex has a number for '{heuristic}', so A* has no distance estimate.");
        rule.Reject("bidirectional", "Bidirectional search finds the same distance; the rule keeps Dijkstra when no fact calls for another algorithm.");
    }

    /// <summary>Hopcroft–Karp on a bipartite graph, and the greedy maximal matching otherwise.</summary>
    private static void Matching(Rule rule, GraphFacts facts)
    {
        if (facts.IsBipartite)
        {
            rule.Choose("hopcroft-karp", "The graph is bipartite, so Hopcroft–Karp finds a maximum matching: no matching has more pairs.");
            rule.Reject("greedy-maximal", "The greedy matching is maximal, not necessarily maximum: no pair can be added, but a larger matching may exist.");
            return;
        }

        rule.Choose("greedy-maximal", "The graph is not bipartite: it has a cycle of odd length.");
        rule.Because("The greedy matching is maximal, not necessarily maximum: no pair can be added, but a larger matching may exist.");
        rule.Reject("hopcroft-karp", "Hopcroft–Karp needs a bipartite graph, and this graph has a cycle of odd length.");
    }

    /// <summary>Kruskal for sparse graphs, with at most V·log₂V edges, and Prim for denser ones.</summary>
    private static void SpanningTree(Rule rule, GraphFacts facts)
    {
        var vertices = facts.VertexCount;
        var edges = facts.EdgeCount;
        var limit = vertices < 2 ? 0d : vertices * Math.Log2(vertices);
        var bound = $"V·log₂V = {Number(limit, "0.#")}";
        if (edges <= limit)
        {
            rule.Choose("kruskal", $"The graph has {edges} edges, at most {bound} for {vertices} vertices, so it counts as sparse and the rule picks Kruskal.");
            rule.Reject("prim", $"The rule picks Prim for dense graphs, with more than {bound} edges; this graph has {edges}.");
            return;
        }

        rule.Choose("prim", $"The graph has {edges} edges, more than {bound} for {vertices} vertices, so it counts as dense and the rule picks Prim.");
        rule.Reject("kruskal", $"The rule picks Kruskal for sparse graphs, with at most {bound} edges; this graph has {edges}.");
    }

    /// <summary>Floyd–Warshall from density 0.25, and Johnson below it.</summary>
    private static void AllPairs(Rule rule, GraphFacts facts)
    {
        var density = Number(facts.Density, "0.###");
        var threshold = Number(DenseAllPairsDensity, "0.##");
        if (facts.Density >= DenseAllPairsDensity)
        {
            rule.Choose("floyd-warshall", $"The graph has density {density}, at least {threshold}, so it counts as dense and the rule picks Floyd–Warshall.");
            rule.Reject("johnson", $"The rule picks Johnson for sparse graphs, with density below {threshold}; this graph has {density}.");
            return;
        }

        rule.Choose("johnson", $"The graph has density {density}, below {threshold}, so it counts as sparse and the rule picks Johnson.");
        rule.Reject("floyd-warshall", $"The rule picks Floyd–Warshall for dense graphs, with density {threshold} or more; this graph has {density}.");
    }

    /// <summary>Topological sort, which reports a cycle instead of an order when there is one.</summary>
    private static void Order(Rule rule, GraphFacts facts)
    {
        if (facts.IsAcyclic)
        {
            rule.Choose("topological-sort", "The graph has no cycle, so a topological order exists.");
            rule.Because("In the order, each vertex comes before the vertices its edges point to; when edges point from a dependent to what it depends on, read the order backwards.");
            return;
        }

        rule.Choose("topological-sort", "The graph has a cycle, so no topological order exists; the result lists the vertices on or behind the cycle instead.");
    }

    /// <summary>Weak components, which on a directed graph ignore the edge directions.</summary>
    private static void Components(Rule rule, GraphFacts facts)
    {
        if (facts.Directed)
        {
            rule.Choose("weak-components", "The graph is directed, and weak components ignore the edge directions, so they show which parts are connected at all.");
            rule.Reject("strong-components", "Strong components follow the edge directions; the question 'cycles' asks for them.");
            return;
        }

        rule.Choose("weak-components", "The graph is undirected, so its connected components are its weak components.");
        rule.Reject("strong-components", "On an undirected graph, the strong components are the same as the weak ones.");
    }

    /// <summary>A question with one candidate: that candidate, and the direction the question needs when it needs one.</summary>
    private static void OnlyCandidate(Rule rule, GraphFacts facts)
    {
        var question = rule.Question;
        if (question.Candidates.Count != 1)
        {
            throw new InvalidOperationException($"The question '{question.Key}' has several candidates and no rule to choose between them.");
        }

        var only = question.Candidates[0];
        var reason = $"'graph {only.Command}' is the one command that answers this question.";
        if (question.AppliesTo == "directed" && facts.Directed)
        {
            rule.Choose(only.Algorithm, "The graph is directed, as this question requires.");
            rule.Because(reason);
            return;
        }

        rule.Choose(only.Algorithm, reason);
    }

    private static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);

    /// <summary>The choice being made for one question: the chosen candidate, its reasons and the rejected candidates.</summary>
    private sealed class Rule(Question question)
    {
        private readonly List<string> _reasons = [];
        private readonly List<Rejection> _rejected = [];
        private Candidate? _choice;

        public Question Question { get; } = question;

        public void Choose(string algorithm, string reason)
        {
            _choice = Question.Candidate(algorithm);
            _reasons.Add(reason);
        }

        public void Because(string reason) => _reasons.Add(reason);

        public void Reject(string algorithm, string reason) => _rejected.Add(new Rejection(Question.Candidate(algorithm).Algorithm, reason));

        /// <summary>The advice, once every candidate is either chosen or rejected.</summary>
        public Advice Advice()
        {
            var choice = _choice ?? throw new InvalidOperationException($"The rule for '{Question.Key}' chose no candidate.");
            var decided = _rejected.Select(rejection => rejection.Algorithm).Append(choice.Algorithm).ToHashSet(StringComparer.Ordinal);
            if (Question.Candidates.FirstOrDefault(candidate => !decided.Contains(candidate.Algorithm)) is { } forgotten)
            {
                throw new InvalidOperationException($"The rule for '{Question.Key}' neither chose nor rejected '{forgotten.Algorithm}'.");
            }

            return new Advice(choice, _reasons, _rejected);
        }
    }
}

/// <summary>The advisor's choice: the candidate that answers the question, why, and why each other candidate does not.</summary>
/// <param name="Choice">The chosen candidate.</param>
/// <param name="Reasons">Sentences that cite the facts and rules behind the choice, the deciding one first.</param>
/// <param name="Rejected">Every other candidate of the question, with the reason it was not chosen.</param>
internal sealed record Advice(Candidate Choice, IReadOnlyList<string> Reasons, IReadOnlyList<Rejection> Rejected);

/// <summary>A candidate the advisor did not choose.</summary>
/// <param name="Algorithm">The candidate's algorithm name.</param>
/// <param name="Reason">Why it was not chosen.</param>
internal sealed record Rejection(string Algorithm, string Reason);
