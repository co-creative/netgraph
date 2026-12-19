using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        public int RunRandomWalk(Invocation invocation, string input, string start, int steps, int? seed, string? weightKey) =>
            ExecuteCommon(invocation, () =>
            {
                if (steps < 0)
                {
                    throw CliException.Usage("--steps must not be negative.");
                }

                var graph = LoadGraph(invocation, input);
                if (!graph.Vertices.Contains(start, StringComparer.Ordinal))
                {
                    throw CliException.Algorithm($"Start vertex '{start}' was not found.", CliHints.UnknownVertex(input));
                }

                IReadOnlyList<string> walk;
                if (graph.IsDirected)
                {
                    walk = weightKey is null
                        ? graph.DirectedGraph!.RandomWalk(start, steps, seed).Vertices
                        : graph.DirectedGraph!.RandomWalk(start, steps, edge => ReadNonNegativeWeight(edge, weightKey), seed).Vertices;
                }
                else
                {
                    walk = weightKey is null
                        ? graph.UndirectedGraph!.RandomWalk(start, steps, seed).Vertices
                        : graph.UndirectedGraph!.RandomWalk(start, steps, edge => ReadNonNegativeWeight(edge, weightKey), seed).Vertices;
                }

                var result = new RandomWalkPayload { Start = start, Steps = walk.Count - 1, Vertices = [.. walk] };
                if (invocation.Json)
                {
                    WriteJson(invocation, result);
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

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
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

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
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
    }
}
