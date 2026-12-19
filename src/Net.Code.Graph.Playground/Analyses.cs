using System.Globalization;
using System.Numerics;
using System.Text;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.Playground;

/// <summary>Which vertices an analysis needs from the reader.</summary>
internal enum AnalysisInput
{
    /// <summary>The analysis looks at the whole graph.</summary>
    None,

    /// <summary>The analysis starts from one vertex.</summary>
    From,

    /// <summary>The analysis runs between two vertices.</summary>
    FromTo,
}

/// <summary>
/// One question the playground can answer about a graph, with the graph view it shows the answer in.
/// </summary>
/// <param name="Key">The key used in playground links, such as <c>path</c>.</param>
/// <param name="Title">The name shown in the question list.</param>
/// <param name="Input">The vertices the question needs.</param>
/// <param name="View">The graph view key that shows the answer (see <c>graphView.lens</c>).</param>
/// <param name="DirectedOnly">Whether the question only applies to directed graphs.</param>
internal sealed record Analysis(string Key, string Title, AnalysisInput Input, string View, bool DirectedOnly = false);

/// <summary>
/// The answer to an analysis: a sentence for the reader, the same question in C# and on the command line, and what
/// the graph view should show.
/// </summary>
/// <param name="Answer">The answer, as a sentence.</param>
/// <param name="CSharp">A program that computes the same answer.</param>
/// <param name="Cli">The <c>graph</c> command that computes the same answer.</param>
/// <param name="View">The graph view key that shows the answer.</param>
/// <param name="From">The start vertex the answer used, if any.</param>
/// <param name="To">The end vertex the answer used, if any.</param>
/// <param name="Verdict">What the checker of the answer found, or <see langword="null"/> when the answer has no checker.</param>
/// <param name="Reason">
/// The algorithm the answer used and the advisor's first reason for it, such as <c>Bellman–Ford: An edge has a negative
/// 'weight', …</c>; <see langword="null"/> when the question has one algorithm.
/// </param>
internal sealed record AnalysisResult(string Answer, string CSharp, string Cli, string View, string? From, string? To, AnalysisVerdict? Verdict = null, string? Reason = null);

/// <summary>What the checker of an answer found: whether its certificate holds and what it proves.</summary>
/// <param name="IsValid">Whether the certificate holds.</param>
/// <param name="Claim">What a valid certificate proves, in lower case: <c>optimal</c>, <c>feasible</c>, <c>witnessed</c> or <c>unverifiable</c>.</param>
/// <param name="Detail">The first violation, or <see langword="null"/> when the certificate holds.</param>
internal sealed record AnalysisVerdict(bool IsValid, string Claim, string? Detail = null)
{
    /// <summary>The text of the badge next to the answer, such as <c>verified: optimal</c>.</summary>
    public string Label => IsValid ? $"verified: {Claim}" : "not verified";

    /// <summary>The verdict of a library checker.</summary>
    public static AnalysisVerdict Of<TEdge>(VerificationResult<string, TEdge> check)
    {
        ArgumentNullException.ThrowIfNull(check);
        return new(check.IsValid, check.Claim.ToString().ToLowerInvariant(), check.Violations.FirstOrDefault()?.Message);
    }
}

/// <summary>
/// The questions the playground answers, each computed with Net.Code.Graph and written out as the C# and the
/// <c>graph</c> command that give the same answer. Keys, titles, inputs and the graphs a question applies to come from
/// the question catalogue; where a question has several algorithms, the advisor chooses as <c>graph solve</c> does.
/// </summary>
internal static class Analyses
{
    /// <summary>The playground's questions by ask key, in the order it lists them, with the graph view of each answer.</summary>
    private static readonly (string Ask, string View)[] Views =
    [
        ("path", "structure"),
        ("routes", "structure"),
        ("bfs", "structure"),
        ("dfs", "structure"),
        ("order", "layers"),
        ("components", "components"),
        ("cycles", "cycles"),
        ("weak", "weak"),
        ("tree", "tree"),
        ("matching", "structure"),
        ("rank", "influence"),
        ("coloring", "coloring"),
        ("communities", "communities"),
    ];

    /// <summary>The names the reason line gives the algorithms the advisor chooses between.</summary>
    private static readonly Dictionary<string, string> AlgorithmNames = new(StringComparer.Ordinal)
    {
        ["dijkstra"] = "Dijkstra",
        ["bellman-ford"] = "Bellman–Ford",
        ["astar"] = "A*",
        ["bidirectional"] = "Bidirectional search",
        ["breadth-first"] = "Breadth-first search",
        ["weak-components"] = "Weak components",
        ["kruskal"] = "Kruskal",
        ["prim"] = "Prim",
        ["hopcroft-karp"] = "Hopcroft–Karp",
        ["greedy-maximal"] = "Greedy maximal matching",
        ["louvain"] = "Louvain",
    };

    /// <summary>Gets every analysis, in the order the playground lists them, named as the catalogue names its question.</summary>
    public static IReadOnlyList<Analysis> All { get; } = [.. Views.Select(view => FromCatalogue(view.Ask, view.View))];

    private static Analysis FromCatalogue(string ask, string view)
    {
        var question = QuestionCatalog.Default.FindByPlaygroundAsk(ask)
            ?? throw new InvalidOperationException($"The question catalogue has no question with the playground key '{ask}'.");
        var input = question.Inputs.Count(input => input.Required && input.Kind == "vertex") switch
        {
            0 => AnalysisInput.None,
            1 => AnalysisInput.From,
            _ => AnalysisInput.FromTo,
        };
        return new(ask, question.Title, input, view, DirectedOnly: question.AppliesTo == "directed");
    }

    /// <summary>Gets the analysis the playground opens with.</summary>
    public static Analysis Default => All[0];

    /// <summary>Finds an analysis by key.</summary>
    /// <returns>The analysis, or <see langword="null"/> when the key is unknown.</returns>
    public static Analysis? Find(string? key) => All.FirstOrDefault(analysis => analysis.Key == key);

    /// <summary>Says why an analysis does not apply to a graph.</summary>
    /// <returns>The reason, or <see langword="null"/> when it applies.</returns>
    public static string? WhyUnavailable(Analysis analysis, PlaygroundGraph graph)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        ArgumentNullException.ThrowIfNull(graph);
        if (graph.Document is null)
        {
            return "The graph could not be read.";
        }

        if (analysis.DirectedOnly && !graph.Document.IsDirected)
        {
            return $"{analysis.Title} applies to directed graphs.";
        }

        return analysis.Input != AnalysisInput.None && graph.Vertices.Count == 0 ? "The graph has no vertices." : null;
    }

    /// <summary>
    /// Runs an analysis on a graph.
    /// </summary>
    /// <param name="analysis">The question.</param>
    /// <param name="graph">A graph that was read without error.</param>
    /// <param name="from">The start vertex, for analyses that need one.</param>
    /// <param name="to">The end vertex, for analyses that need one.</param>
    public static AnalysisResult Run(Analysis analysis, PlaygroundGraph graph, string? from, string? to)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        ArgumentNullException.ThrowIfNull(graph);
        var document = graph.Document ?? throw new ArgumentException("The graph could not be read.", nameof(graph));
        if (WhyUnavailable(analysis, graph) is { } reason)
        {
            return new(reason, string.Empty, string.Empty, "structure", null, null);
        }

        from = analysis.Input == AnalysisInput.None ? null : from ?? graph.Vertices[0];
        to = analysis.Input == AnalysisInput.FromTo ? to ?? graph.Vertices[^1] : null;
        var context = new Context(document, graph.WeightKey, graph.FileName);
        try
        {
            var advice = Advise(analysis, context);
            var algorithm = advice?.Choice.Algorithm;
            var (answer, csharp, cli, verdict) = analysis.Key switch
            {
                "path" => ShortestPath(context, from!, to!, algorithm),
                "routes" => AlternativeRoutes(context, from!, to!),
                "bfs" => Traversal(context, from!, breadthFirst: true),
                "dfs" => Traversal(context, from!, breadthFirst: false),
                "order" => TopologicalOrder(context),
                "components" => Components(context),
                "cycles" => Cycles(context),
                "weak" => WeakPoints(context),
                "tree" => SpanningTree(context, algorithm!),
                "matching" => Matching(context, algorithm!),
                "rank" => PageRank(context),
                "coloring" => Coloring(context),
                "communities" => Communities(context),
                _ => throw new ArgumentOutOfRangeException(nameof(analysis), analysis.Key, "Unknown analysis."),
            };
            var why = advice is null ? null : $"{AlgorithmNames[advice.Choice.Algorithm]}: {advice.Reasons[0]}";
            return new(answer, csharp, cli, analysis.View, from, to, verdict, why);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return new(Clean(exception), string.Empty, string.Empty, "structure", from, to);
        }
    }

    /// <summary>
    /// The advisor's choice for a question with several algorithms, as <c>graph solve</c> makes it; <see langword="null"/>
    /// for a question with one, for a shortest path that counts steps, which has no weights to decide on, and for cut
    /// vertices and bridges, which the playground answers both.
    /// </summary>
    private static Advice? Advise(Analysis analysis, Context context)
    {
        var question = QuestionCatalog.Default.FindByPlaygroundAsk(analysis.Key)!;
        if (question.Candidates.Count < 2 || analysis.Key == "weak" || (analysis.Key == "path" && context.WeightKey is null))
        {
            return null;
        }

        return AlgorithmAdvisor.Advise(question, new GraphFacts(context.Document, context.WeightKey ?? GraphDocument.WeightAttribute));
    }

    private static (string, string, string, AnalysisVerdict?) ShortestPath(Context context, string from, string to, string? algorithm)
    {
        if (algorithm == "bellman-ford")
        {
            return BellmanFord(context, from, to);
        }

        var document = context.Document;
        var key = context.WeightKey;
        var (path, verdict) = (document.IsDirected, key) switch
        {
            (true, null) => Certified(
                document.DirectedGraph!.ShortestPath(from, to),
                () => document.DirectedGraph!.ShortestPaths(from),
                result => result.Verify(document.DirectedGraph!, _ => 1),
                to),
            (true, _) => Certified(
                document.DirectedGraph!.ShortestPath(from, to, context.Weight),
                () => document.DirectedGraph!.Dijkstra(from, context.Weight),
                result => result.Verify(document.DirectedGraph!, context.Weight),
                to),
            (false, null) => Certified(
                document.UndirectedGraph!.ShortestPath(from, to),
                () => document.UndirectedGraph!.ShortestPaths(from),
                result => result.Verify(document.UndirectedGraph!, _ => 1),
                to),
            (false, _) => Certified(
                document.UndirectedGraph!.ShortestPath(from, to, context.Weight),
                () => document.UndirectedGraph!.Dijkstra(from, context.Weight),
                result => result.Verify(document.UndirectedGraph!, context.Weight),
                to),
        };
        var answer = path?.ToString() ?? $"There is no path from {from} to {to}{(document.IsDirected ? " along the edge directions" : string.Empty)}.";
        var weight = key is null ? string.Empty : ", link => link.Weight";
        var code = context.Code(CodeShape.AsRead, $"""
            var path = graph.ShortestPath({Literal(from)}, {Literal(to)}{weight});
            Console.WriteLine(path?.ToString() ?? "No path");
            """);
        return (answer, code, context.Cli("run shortest-path", $"--source {Quote(from)} --target {Quote(to)}{WeightOption(key)}"), verdict);
    }

    /// <summary>
    /// A shortest path on a graph with a negative weight. On an undirected graph such an edge is itself a negative
    /// cycle, because walking it back and forth lowers the cost without end.
    /// </summary>
    private static (string, string, string, AnalysisVerdict?) BellmanFord(Context context, string from, string to)
    {
        var cli = context.Cli("run shortest-path", $"--source {Quote(from)} --target {Quote(to)}{WeightOption(context.WeightKey)} --algorithm bellman-ford");
        if (!context.Document.IsDirected)
        {
            return ("There is no shortest path: an undirected edge with a negative weight is a negative cycle, which lowers the cost each time it is walked back and forth.", string.Empty, cli, null);
        }

        var graph = context.Document.DirectedGraph!;
        var result = graph.BellmanFord(from, context.Weight);
        var answer = result.HasNegativeCycle
            ? $"There is no shortest path: the negative cycle {string.Join(" -> ", result.NegativeCycle.Select(edge => edge.Source).Append(result.NegativeCycle[0].Source))} lowers the cost each time it is walked."
            : result.Paths.TryGetPath(to, out var path)
                ? path.ToString()
                : $"There is no path from {from} to {to} along the edge directions.";
        var code = context.Code(CodeShape.AsRead, $"""
            var result = graph.BellmanFord({Literal(from)}, link => link.Weight);
            Console.WriteLine(result.HasNegativeCycle
                ? "Negative cycle " + string.Join(" -> ", result.NegativeCycle.Select(edge => edge.Source))
                : result.Paths.TryGetPath({Literal(to)}, out var path) ? path.ToString() : "No path");
            """);
        return (answer, code, cli, AnalysisVerdict.Of(result.Verify(graph, context.Weight)));
    }

    private static string WeightOption(string? key) =>
        key is null || key == GraphDocument.WeightAttribute ? string.Empty : $" --weight-key {Quote(key)}";

    /// <summary>
    /// The verdict on a path from an early-stopped search: a full run from the source is the certificate, its checker
    /// proves it, and the path must agree with the certified distance to the target.
    /// </summary>
    private static (object? Path, AnalysisVerdict Verdict) Certified<TEdge, TCost>(
        GraphPath<string, TEdge, TCost>? path,
        Func<ShortestPathResult<string, TEdge, TCost>> runFull,
        Func<ShortestPathResult<string, TEdge, TCost>, VerificationResult<string, TEdge>> verify,
        string to)
        where TEdge : IEdge<string>
        where TCost : struct, INumber<TCost>
    {
        var full = runFull();
        var verdict = AnalysisVerdict.Of(verify(full));
        var reached = full.TryGetDistance(to, out var distance);
        string? disagreement = (path, reached) switch
        {
            (null, true) => $"The search found no path, but {to} is reachable at distance {distance}.",
            (not null, false) => $"The search found a path, but the certificate does not reach {to}.",
            (not null, true) when !SameCost(double.CreateTruncating(path.Cost), double.CreateTruncating(distance)) =>
                $"The path costs {path.Cost}, but the certified distance is {distance}.",
            _ => null,
        };
        return (path, disagreement is null || !verdict.IsValid ? verdict : verdict with { IsValid = false, Detail = disagreement });
    }

    private static bool SameCost(double first, double second) =>
        Math.Abs(first - second) <= 1e-9 * Math.Max(1d, Math.Max(Math.Abs(first), Math.Abs(second)));

    private const int RouteCount = 3;

    private static (string, string, string, AnalysisVerdict?) AlternativeRoutes(Context context, string from, string to)
    {
        var document = context.Document;
        var key = context.WeightKey;
        IReadOnlyList<object> paths = (document.IsDirected, key) switch
        {
            (true, null) => [.. document.DirectedGraph!.KShortestPaths(from, to, RouteCount)],
            (true, _) => [.. document.DirectedGraph!.KShortestPaths(from, to, RouteCount, context.Weight)],
            (false, null) => [.. document.UndirectedGraph!.KShortestPaths(from, to, RouteCount)],
            (false, _) => [.. document.UndirectedGraph!.KShortestPaths(from, to, RouteCount, context.Weight)],
        };
        var answer = paths.Count == 0
            ? $"There is no path from {from} to {to}{(document.IsDirected ? " along the edge directions" : string.Empty)}."
            : string.Join(Environment.NewLine, paths.Select((path, index) => $"{(index + 1).ToString(CultureInfo.InvariantCulture)}. {path}"));
        var weight = key is null ? string.Empty : ", link => link.Weight";
        var code = context.Code(CodeShape.AsRead, $$"""
            var routes = graph.KShortestPaths({{Literal(from)}}, {{Literal(to)}}, {{RouteCount.ToString(CultureInfo.InvariantCulture)}}{{weight}});
            if (routes.Count == 0)
            {
                Console.WriteLine("No path");
            }

            foreach (var route in routes)
            {
                Console.WriteLine(route);
            }
            """);
        return (answer, code, context.Cli("run k-shortest-paths", $"--source {Quote(from)} --target {Quote(to)} --k {RouteCount.ToString(CultureInfo.InvariantCulture)}{WeightOption(key)}"), null);
    }

    private static (string, string, string, AnalysisVerdict?) Traversal(Context context, string from, bool breadthFirst)
    {
        var document = context.Document;
        IReadOnlyList<string> order = (document.IsDirected, breadthFirst) switch
        {
            (true, true) => document.DirectedGraph!.BreadthFirst(from).VisitOrder,
            (true, false) => document.DirectedGraph!.DepthFirst(from).VisitOrder,
            (false, true) => document.UndirectedGraph!.BreadthFirst(from).VisitOrder,
            (false, false) => document.UndirectedGraph!.DepthFirst(from).VisitOrder,
        };
        var method = breadthFirst ? "BreadthFirst" : "DepthFirst";
        var unreached = context.Vertices.Count - order.Count;
        var answer = string.Join(" -> ", order) + (unreached > 0 ? $"{Environment.NewLine}{Count(unreached, "vertex", "vertices")} cannot be reached from {from}." : string.Empty);
        var code = context.Code(CodeShape.AsRead, $"""
            var order = graph.{method}({Literal(from)});
            Console.WriteLine(string.Join(" -> ", order));
            """);
        return (answer, code, context.Cli("run traversal", $"--start {Quote(from)} --strategy {(breadthFirst ? "bfs" : "dfs")}"), null);
    }

    private static (string, string, string, AnalysisVerdict?) TopologicalOrder(Context context)
    {
        var sort = context.Document.DirectedGraph!.TopologicalSort();
        var answer = sort.HasCycle
            ? $"There is no order: the graph has a cycle. These vertices are on it or wait for it: {string.Join(", ", context.InReadingOrder([[.. sort.CycleVertices]])[0])}."
            : string.Join(" -> ", sort.Order);
        var code = context.Code(CodeShape.AsRead, """
            var sort = graph.TopologicalSort();
            Console.WriteLine(sort.HasCycle
                ? "Cycle through " + string.Join(", ", sort.CycleVertices)
                : string.Join(" -> ", sort.Order));
            """);
        return (answer, code, context.Cli("run topological-sort"), AnalysisVerdict.Of(sort.Verify(context.Document.DirectedGraph!)));
    }

    private static (string, string, string, AnalysisVerdict?) Components(Context context)
    {
        var directed = context.Document.IsDirected;
        var result = directed ? context.Directed.WeaklyConnectedComponents() : context.Undirected.ConnectedComponents();
        var components = context.InReadingOrder(result.Components);
        var answer = $"{Count(components.Count, "component", "components")}: {string.Join(" ", components.Select(Set))}";
        var method = directed ? "WeaklyConnectedComponents" : "ConnectedComponents";
        var code = context.Code(directed ? CodeShape.Directed : CodeShape.Undirected, $$"""
            var components = graph.{{method}}();
            foreach (var component in components.Components)
            {
                Console.WriteLine(string.Join(", ", component));
            }
            """);
        var check = directed ? result.Verify(context.Directed, ComponentKind.Weak) : result.Verify(context.Undirected);
        return (answer, code, context.Cli("run components", "--kind weak"), AnalysisVerdict.Of(check));
    }

    private static (string, string, string, AnalysisVerdict?) Cycles(Context context)
    {
        var graph = context.Document.DirectedGraph!;
        var strong = graph.StronglyConnectedComponents();
        var cyclic = context.InReadingOrder(strong.Components
            .Where(component => component.Count > 1 || graph.OutEdges(component[0]).Any(edge => edge.Target == component[0])));
        var answer = cyclic.Count == 0
            ? "The graph has no cycles: every strongly connected component is a single vertex."
            : $"{Count(cyclic.Count, "strong component contains", "strong components contain")} a cycle: {string.Join(" ", cyclic.Select(Set))}";
        var code = context.Code(CodeShape.AsRead, """
            var cycles = graph.StronglyConnectedComponents().Components
                .Where(c => c.Count > 1 || graph.OutEdges(c[0]).Any(e => e.Target == c[0]))
                .ToList();
            Console.WriteLine(cycles.Count == 0 ? "No cycles" : $"{cycles.Count} with a cycle:");
            foreach (var component in cycles)
            {
                Console.WriteLine(string.Join(", ", component));
            }
            """);
        return (answer, code, context.Cli("run components", "--kind strong"), AnalysisVerdict.Of(strong.Verify(graph, ComponentKind.Strong)));
    }

    private static (string, string, string, AnalysisVerdict?) WeakPoints(Context context)
    {
        var weak = context.Undirected.AnalyzeConnectivity();
        var cut = weak.ArticulationPoints.Count == 0 ? "no cut vertices" : $"cut {(weak.ArticulationPoints.Count == 1 ? "vertex" : "vertices")} {string.Join(", ", weak.ArticulationPoints)}";
        var bridges = weak.Bridges.Count == 0 ? "no bridges" : $"{(weak.Bridges.Count == 1 ? "bridge" : "bridges")} {string.Join(", ", weak.Bridges.Select(edge => $"{edge.Source} -- {edge.Target}"))}";
        var answer = $"{char.ToUpperInvariant(cut[0])}{cut[1..]}; {bridges}.";
        var code = context.Code(CodeShape.Undirected, """
            var weak = graph.AnalyzeConnectivity();
            Console.WriteLine("Cut vertices: " + string.Join(", ", weak.ArticulationPoints));
            Console.WriteLine("Bridges: " + string.Join(", ", weak.Bridges.Select(b => $"{b.Source} -- {b.Target}")));
            """);
        return (answer, code, context.Cli("run cut-vertices") + Environment.NewLine + context.Cli("run bridges"), null);
    }

    private static (string, string, string, AnalysisVerdict?) SpanningTree(Context context, string algorithm)
    {
        var prim = algorithm == "prim";
        var forest = prim
            ? context.Undirected.PrimMinimumSpanningForest(context.UndirectedWeight)
            : context.Undirected.KruskalMinimumSpanningForest(context.UndirectedWeight);
        var edges = string.Join(", ", forest.Edges.Select(edge => context.WeightKey is null
            ? $"{edge.Source} -- {edge.Target}"
            : $"{edge.Source} -- {edge.Target} ({Number(context.UndirectedWeight(edge))})"));
        var kind = forest.IsSpanningTree ? "Spanning tree" : $"Spanning forest of {forest.ComponentCount} trees";
        var answer = $"{kind}, total weight {Number(forest.TotalWeight)}: {edges}";
        var weight = context.WeightKey is null ? "_ => 1" : "link => link.Weight";
        var code = context.Code(CodeShape.Undirected, $$$"""
            var tree = graph.{{{(prim ? "Prim" : "Kruskal")}}}MinimumSpanningForest({{{weight}}});
            Console.WriteLine($"Total weight {tree.TotalWeight}");
            foreach (var edge in tree.Edges)
            {
                Console.WriteLine($"{edge.Source} -- {edge.Target}");
            }
            """);
        return (
            answer,
            code,
            "# graph view draws the spanning tree (press 7 in the view):" + Environment.NewLine + $"graph view {context.FileName}",
            AnalysisVerdict.Of(forest.Verify(context.Undirected, context.UndirectedWeight)));
    }

    private static (string, string, string, AnalysisVerdict?) Matching(Context context, string algorithm)
    {
        var maximum = algorithm == "hopcroft-karp";
        var matching = maximum
            ? context.Undirected.HopcroftKarpMaximumBipartiteMatching(context.Undirected.Bipartition().Left.ToHashSet(StringComparer.Ordinal).Contains)
            : context.Undirected.GreedyMaximalMatching();
        var answer = matching.Size == 0
            ? "The graph has no edges to match."
            : $"{Count(matching.Size, "pair", "pairs")}: {string.Join(", ", matching.Edges.Select(edge => $"{edge.Source} -- {edge.Target}"))}";
        var call = maximum
            ? "graph.HopcroftKarpMaximumBipartiteMatching(graph.Bipartition().Left.Contains)"
            : "graph.GreedyMaximalMatching()";
        var code = context.Code(CodeShape.Undirected, $$"""
            var matching = {{call}};
            foreach (var pair in matching.Edges)
            {
                Console.WriteLine($"{pair.Source} -- {pair.Target}");
            }
            """);
        var cli = context.Cli(maximum ? "run bipartite-matching" : "run maximal-matching");
        return (answer, code, cli, AnalysisVerdict.Of(matching.Verify(context.Undirected)));
    }

    private static (string, string, string, AnalysisVerdict?) PageRank(Context context)
    {
        var document = context.Document;
        var rank = document.IsDirected ? document.DirectedGraph!.PageRank() : document.UndirectedGraph!.PageRank();
        var top = rank.Scores.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal).Take(5);
        var answer = string.Join(", ", top.Select(pair => $"{pair.Key} {pair.Value.ToString("0.000", CultureInfo.InvariantCulture)}"))
            + (rank.Scores.Count > 5 ? ", …" : string.Empty);
        var code = context.Code(CodeShape.AsRead, """
            var rank = graph.PageRank();
            foreach (var (vertex, score) in rank.Scores.OrderByDescending(pair => pair.Value))
            {
                Console.WriteLine($"{vertex} {score:0.000}");
            }
            """);
        return (answer, code, context.Cli("run pagerank"), null);
    }

    private static (string, string, string, AnalysisVerdict?) Coloring(Context context)
    {
        var coloring = context.Undirected.GreedyColoring();
        var groups = context.InReadingOrder(coloring.Colors.GroupBy(pair => pair.Value).Select(group => group.Select(pair => pair.Key).ToList()))
            .Select(Set);
        var answer = $"{Count(coloring.ColorCount, "color", "colors")}: {string.Join(" ", groups)}";
        var code = context.Code(CodeShape.Undirected, """
            var coloring = graph.GreedyColoring();
            foreach (var group in coloring.Colors.GroupBy(pair => pair.Value))
            {
                Console.WriteLine($"Color {group.Key}: {string.Join(", ", group.Select(pair => pair.Key))}");
            }
            """);
        return (answer, code, context.Cli("run coloring"), AnalysisVerdict.Of(coloring.Verify(context.Undirected)));
    }

    private static (string, string, string, AnalysisVerdict?) Communities(Context context)
    {
        var communities = context.Undirected.Louvain(context.UndirectedWeight);
        var groups = context.InReadingOrder(communities.Communities).Select(Set);
        var modularity = communities.Modularity.ToString("0.000", CultureInfo.InvariantCulture);
        var answer = $"{Count(communities.Count, "community", "communities")}, modularity {modularity}: {string.Join(" ", groups)}";
        var weight = context.WeightKey is null ? string.Empty : "link => link.Weight";
        var code = context.Code(CodeShape.Undirected, $$"""
            var communities = graph.Louvain({{weight}});
            Console.WriteLine($"Modularity {communities.Modularity:0.000}");
            foreach (var community in communities.Communities)
            {
                Console.WriteLine(string.Join(", ", community));
            }
            """);
        var weightOption = context.WeightKey is null ? string.Empty : $"--weight-key {Quote(context.WeightKey)}";
        return (answer, code, context.Cli("run communities", weightOption), null);
    }

    private static string Set(IReadOnlyList<string> vertices) => "{" + string.Join(", ", vertices) + "}";

    private static string Count(int count, string singular, string plural) =>
        $"{count.ToString(CultureInfo.InvariantCulture)} {(count == 1 ? singular : plural)}";

    private static string Number(double value) => value.ToString("G", CultureInfo.InvariantCulture);

    private static string Literal(string value) =>
        "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal) + "\"";

    private static string Quote(string value) =>
        value.Length > 0 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.') ? value : "\"" + value.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    private static string Clean(Exception exception) =>
        exception is ArgumentException { ParamName: { } name }
            ? exception.Message.Replace($" (Parameter '{name}')", string.Empty, StringComparison.Ordinal)
            : exception.Message;

    /// <summary>How the generated C# builds the graph.</summary>
    private enum CodeShape
    {
        /// <summary>Directed or undirected, as the text declares it.</summary>
        AsRead,

        /// <summary>Directed, whatever the text declares.</summary>
        Directed,

        /// <summary>Undirected; a directed graph contributes each connected pair once.</summary>
        Undirected,
    }

    /// <summary>One graph, prepared for the analyses: its projections and the code that rebuilds it.</summary>
    private sealed class Context(GraphDocument document, string? weightKey, string fileName)
    {
        private DirectedAdjacencyGraph<string, AttributedEdge>? _directed;
        private UndirectedGraph<string, AttributedEdge>? _undirected;
        private Dictionary<string, int>? _position;

        public GraphDocument Document { get; } = document;

        public string? WeightKey { get; } = weightKey;

        public IReadOnlyList<string> Vertices { get; } = [.. document.Vertices];

        public string FileName { get; } = fileName;

        /// <summary>The graph as a directed graph; an undirected graph keeps each edge in the direction it was written.</summary>
        public DirectedAdjacencyGraph<string, AttributedEdge> Directed => _directed ??= Document.IsDirected ? Document.DirectedGraph! : ToDirected();

        /// <summary>The graph as an undirected graph; a directed graph keeps one edge per connected pair, the lightest.</summary>
        public UndirectedGraph<string, AttributedEdge> Undirected => _undirected ??= Document.IsDirected ? ToUndirected() : Document.UndirectedGraph!;

        /// <summary>Orders each group's vertices, and then the groups, by where the text first mentions them.</summary>
        public IReadOnlyList<IReadOnlyList<string>> InReadingOrder(IEnumerable<IReadOnlyList<string>> groups)
        {
            _position ??= Vertices.Select((vertex, index) => (vertex, index)).ToDictionary(pair => pair.vertex, pair => pair.index, StringComparer.Ordinal);
            var position = _position;
            return [.. groups
                .Select(group => (IReadOnlyList<string>)[.. group.OrderBy(vertex => position[vertex])])
                .OrderBy(group => position[group[0]])];
        }

        public double Weight(AttributedEdge edge) =>
            edge.TryGetNumber(WeightKey!, out var value) ? value : throw new ArgumentException($"Edge {edge.Source} -> {edge.Target} has no number for '{WeightKey}'.");

        public double UndirectedWeight(AttributedEdge edge) => WeightKey is null ? 1 : Weight(edge);

        public string Cli(string command, string arguments = "") => $"graph {command} --input {FileName}{(arguments.Length == 0 ? string.Empty : " " + arguments)}";

        /// <summary>Writes a complete program: the graph, built with a collection expression, then the analysis.</summary>
        public string Code(CodeShape shape, string analysis)
        {
            var directed = shape switch
            {
                CodeShape.Directed => true,
                CodeShape.Undirected => false,
                _ => Document.IsDirected,
            };
            var edges = (directed || !Document.IsDirected ? Document.Edges : Undirected.Edges).ToList();
            var weighted = WeightKey is not null;
            var code = new StringBuilder();
            code.AppendLine("using Net.Code.Graph;");

            code.AppendLine();
            if (shape == CodeShape.Undirected && Document.IsDirected)
            {
                code.AppendLine("// This question is about an undirected graph, so each connected pair becomes one undirected edge.");
            }

            code.AppendLine(CultureInfo.InvariantCulture, $"var graph = Graph.{(directed ? "CreateDirected" : "CreateUndirected")}<{(weighted ? "string, Link" : "string")}>(");
            code.AppendLine("[");
            foreach (var edge in edges)
            {
                var weight = weighted ? ", " + Number(Weight(edge)) : string.Empty;
                code.AppendLine(CultureInfo.InvariantCulture, $"    new({Literal(edge.Source)}, {Literal(edge.Target)}{weight}),");
            }

            code.AppendLine("]);");
            var connected = edges.SelectMany(edge => new[] { edge.Source, edge.Target }).ToHashSet(StringComparer.Ordinal);
            foreach (var vertex in Vertices.Where(vertex => !connected.Contains(vertex)))
            {
                code.AppendLine(CultureInfo.InvariantCulture, $"graph.AddVertex({Literal(vertex)});");
            }

            code.AppendLine();
            code.AppendLine(analysis.ReplaceLineEndings("\n").TrimEnd());
            if (weighted)
            {
                code.AppendLine();
                code.AppendLine("record Link(string Source, string Target, double Weight) : IEdge<string>;");
            }

            return code.ToString().ReplaceLineEndings("\n");
        }

        private DirectedAdjacencyGraph<string, AttributedEdge> ToDirected()
        {
            var graph = Graph.CreateDirected<string, AttributedEdge>(StringComparer.Ordinal);
            foreach (var vertex in Vertices)
            {
                graph.AddVertex(vertex);
            }

            foreach (var edge in Document.Edges)
            {
                graph.AddEdge(edge);
            }

            return graph;
        }

        private UndirectedGraph<string, AttributedEdge> ToUndirected()
        {
            var graph = Graph.CreateUndirected<string, AttributedEdge>(StringComparer.Ordinal);
            foreach (var vertex in Vertices)
            {
                graph.AddVertex(vertex);
            }

            var lightest = new Dictionary<(string, string), AttributedEdge>();
            var order = new List<(string, string)>();
            foreach (var edge in Document.Edges)
            {
                var pair = string.CompareOrdinal(edge.Source, edge.Target) <= 0 ? (edge.Source, edge.Target) : (edge.Target, edge.Source);
                if (!lightest.TryGetValue(pair, out var kept))
                {
                    order.Add(pair);
                    lightest[pair] = edge;
                }
                else if (WeightKey is not null && Weight(edge) < Weight(kept))
                {
                    lightest[pair] = edge;
                }
            }

            foreach (var pair in order)
            {
                graph.AddEdge(lightest[pair]);
            }

            return graph;
        }
    }
}
