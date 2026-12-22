using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>How <c>run random-walk</c> chooses the next edge.</summary>
    /// <param name="Seed">The value of <c>--seed</c>, if any.</param>
    /// <param name="WeightKey">The value of <c>--weight-key</c>, if any.</param>
    /// <param name="VanishingFactor">The value of <c>--vanishing-factor</c>, if any.</param>
    /// <param name="RoundRobin">Whether <c>--round-robin</c> was given.</param>
    internal sealed record WalkRule(int? Seed, string? WeightKey, double? VanishingFactor, bool RoundRobin)
    {
        /// <exception cref="CliException">The options contradict each other, or the factor is not between 0 and 1.</exception>
        public void Validate()
        {
            if (RoundRobin && (Seed is not null || WeightKey is not null || VanishingFactor is not null))
            {
                throw CliException.Usage("--round-robin leaves nothing to chance: it takes no --seed, --weight-key or --vanishing-factor.");
            }

            if (VanishingFactor is not (null or (>= 0 and <= 1)))
            {
                throw CliException.Usage("--vanishing-factor must be a number from 0 to 1.");
            }
        }

        public IReadOnlyList<string> Walk(IReadOnlyDirectedGraph<string, AttributedEdge> graph, string start, int steps, Func<AttributedEdge, double>? weight) =>
            ((RoundRobin, VanishingFactor, weight) switch
            {
                (true, _, _) => graph.RoundRobinWalk(start, steps),
                (_, { } factor, _) => graph.VanishingRandomWalk(start, steps, factor, weight, Seed),
                (_, _, null) => graph.RandomWalk(start, steps, Seed),
                _ => graph.RandomWalk(start, steps, weight, Seed),
            }).Vertices;

        public IReadOnlyList<string> Walk(IReadOnlyUndirectedGraph<string, AttributedEdge> graph, string start, int steps, Func<AttributedEdge, double>? weight) =>
            ((RoundRobin, VanishingFactor, weight) switch
            {
                (true, _, _) => graph.RoundRobinWalk(start, steps),
                (_, { } factor, _) => graph.VanishingRandomWalk(start, steps, factor, weight, Seed),
                (_, _, null) => graph.RandomWalk(start, steps, Seed),
                _ => graph.RandomWalk(start, steps, weight, Seed),
            }).Vertices;
    }

    internal sealed partial class CommandRuntime
    {
        public int RunRandomWalk(Invocation invocation, string input, string start, int steps, WalkRule rule) =>
            ExecuteCommon(invocation, () =>
            {
                if (steps < 0)
                {
                    throw CliException.Usage("--steps must not be negative.");
                }

                rule.Validate();

                var graph = LoadGraph(invocation, input);
                if (!graph.Vertices.Contains(start, StringComparer.Ordinal))
                {
                    throw CliException.Algorithm($"Start vertex '{start}' was not found.", CliHints.UnknownVertex(input));
                }

                Func<AttributedEdge, double>? weight = rule.WeightKey is { } key ? edge => ReadNonNegativeWeight(edge, key) : null;
                var walk = graph.IsDirected
                    ? rule.Walk(graph.DirectedGraph!, start, steps, weight)
                    : rule.Walk(graph.UndirectedGraph!, start, steps, weight);

                var result = new RandomWalkPayload { Start = start, Steps = walk.Count - 1, Vertices = [.. walk] };
                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                _console.WriteLine($"start: {result.Start}");
                _console.WriteLine($"steps: {result.Steps}");
                _console.WriteLine($"walk: {string.Join(" -> ", result.Vertices)}");
                return ExitCodes.Success;
            });

        public int RunLowestCommonAncestor(Invocation invocation, string input, string root, string first, string second) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                foreach (var (vertex, role) in new[] { (root, "Root"), (first, "First"), (second, "Second") })
                {
                    if (!graph.Vertices.Contains(vertex, StringComparer.Ordinal))
                    {
                        throw CliException.Algorithm($"{role} vertex '{vertex}' was not found.", CliHints.UnknownVertex(input));
                    }
                }

                Algorithms.Trees.LowestCommonAncestorsResult<string> answer;
                try
                {
                    answer = graph.IsDirected
                        ? graph.DirectedGraph!.LowestCommonAncestors(root, [(first, second)])
                        : graph.UndirectedGraph!.LowestCommonAncestors(root, [(first, second)]);
                }
                catch (InvalidOperationException exception)
                {
                    throw CliException.Algorithm(exception.Message);
                }

                var result = new LowestCommonAncestorPayload
                {
                    Root = root,
                    First = first,
                    Second = second,
                    Ancestor = answer.TryGetAncestor(0, out var ancestor) ? ancestor : null,
                };

                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                _console.WriteLine($"root: {result.Root}");
                _console.WriteLine($"pair: {result.First}, {result.Second}");
                _console.WriteLine(result.Ancestor is null ? "ancestor: none (a vertex is not below the root)" : $"ancestor: {result.Ancestor}");
                return ExitCodes.Success;
            });

        public int RunSpanningTree(Invocation invocation, string input, string algorithm, string weightKey) =>
            ExecuteCommon(invocation, () =>
            {
                var name = algorithm.ToLowerInvariant();
                if (name is not ("kruskal" or "prim"))
                {
                    throw CliException.Usage("Algorithm must be one of: kruskal, prim.");
                }

                var graph = LoadGraph(invocation, input);
                var references = EdgeReferenceMap.For(graph);
                var undirected = AsUndirectedGraph(graph, references);
                Func<AttributedEdge, double> weight = graph.Edges.Any(edge => edge.Attributes.ContainsKey(weightKey))
                    ? edge => ReadWeight(edge, weightKey)
                    : static _ => 1d;
                var forest = name == "kruskal"
                    ? undirected.KruskalMinimumSpanningForest(weight)
                    : undirected.PrimMinimumSpanningForest(weight);
                EdgeReference[] edges = [.. forest.Edges.Select(edge => references[edge])];
                var result = new SpanningTreePayload
                {
                    Algorithm = name,
                    InputDirected = graph.IsDirected,
                    Edges = edges,
                    TotalWeight = forest.TotalWeight,
                    ComponentCount = forest.ComponentCount,
                    IsSpanningTree = forest.IsSpanningTree,
                    Certificate = invocation.Verify ? new SpanningTreeCertificate(edges) : null,
                    Verification = invocation.Verify ? VerificationPayload.From(forest.Verify(undirected, weight), references) : null,
                };

                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                _console.WriteLine($"algorithm: {result.Algorithm}");
                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"totalWeight: {Format(result.TotalWeight)}");
                _console.WriteLine($"componentCount: {result.ComponentCount}");
                _console.WriteLine($"isSpanningTree: {result.IsSpanningTree.ToString().ToLowerInvariant()}");
                foreach (var edge in forest.Edges)
                {
                    _console.WriteLine($"edge: {edge.Source} -- {edge.Target} ({Format(weight(edge))})");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunRandomTree(Invocation invocation, string input, int? seed, string? weightKey, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var references = EdgeReferenceMap.For(graph);
                Func<AttributedEdge, double>? weight = weightKey is null ? null : edge => ReadNonNegativeWeight(edge, weightKey);
                var forest = AsUndirectedGraph(graph, references).RandomSpanningForest(weight, seed, cancellationToken);
                var result = new RandomTreePayload
                {
                    InputDirected = graph.IsDirected,
                    Edges = [.. forest.Edges.Select(edge => references[edge])],
                    ComponentCount = forest.ComponentCount,
                    IsSpanningTree = forest.IsSpanningTree,
                };
                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"componentCount: {result.ComponentCount}");
                _console.WriteLine($"isSpanningTree: {result.IsSpanningTree.ToString().ToLowerInvariant()}");
                foreach (var edge in result.Edges)
                {
                    _console.WriteLine($"edge: {edge.Source} -- {edge.Target}");
                }

                return ExitCodes.Success;
            });
    }
}
