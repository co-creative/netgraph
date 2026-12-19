using Net.Code.Graph.Serialization;

using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        public int RunEulerian(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var traversal = graph.IsDirected
                    ? graph.DirectedGraph!.EulerianTraversal()
                    : graph.UndirectedGraph!.EulerianTraversal();
                var result = new EulerianPayload
                {
                    InputDirected = graph.IsDirected,
                    HasEulerianPath = traversal.HasEulerianPath,
                    HasEulerianCircuit = traversal.HasEulerianCircuit,
                    Path = [.. traversal.VertexPath],
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"hasEulerianPath: {result.HasEulerianPath.ToString().ToLowerInvariant()}");
                _console.WriteLine($"hasEulerianCircuit: {result.HasEulerianCircuit.ToString().ToLowerInvariant()}");
                _console.WriteLine($"path: {string.Join(" -> ", result.Path)}");
                return ExitCodes.Success;
            });

        public int RunCondensation(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var condensation = AsDirectedGraph(graph).Condensation();
                var result = new CondensationPayload
                {
                    InputDirected = graph.IsDirected,
                    Components = [.. condensation.Components.Select(component => (IReadOnlyList<string>)[.. component])],
                    Edges = [.. condensation.Graph.Edges.Select(edge => new ComponentEdgePayload(edge.Source, edge.Target, edge.Edges.Count))],
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"componentCount: {result.Components.Count}");
                for (var i = 0; i < result.Components.Count; i++)
                {
                    _console.WriteLine($"component[{i}]: {string.Join(", ", result.Components[i])}");
                }

                _console.WriteLine($"edgeCount: {result.Edges.Count}");
                foreach (var edge in result.Edges)
                {
                    _console.WriteLine($"{edge.Source} -> {edge.Target} ({edge.EdgeCount} {(edge.EdgeCount == 1 ? "edge" : "edges")})");
                }

                return ExitCodes.Success;
            });

        public int RunTransitiveClosure(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var directed = AsDirectedGraph(graph);
                var original = new HashSet<AttributedEdge>(directed.Edges, ReferenceEqualityComparer.Instance);
                var closure = directed.TransitiveClosure((source, target) => new AttributedEdge(source, target));
                var result = new TransitiveClosurePayload
                {
                    InputDirected = graph.IsDirected,
                    Edges = [.. closure.Edges.Select(edge => new ClosureEdgePayload(edge.Source, edge.Target) { Added = !original.Contains(edge) })],
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"edgeCount: {result.Edges.Count}");
                _console.WriteLine($"addedCount: {result.Edges.Count(edge => edge.Added)}");
                foreach (var edge in result.Edges)
                {
                    _console.WriteLine($"{edge.Source} -> {edge.Target}{(edge.Added ? " (added)" : string.Empty)}");
                }

                return ExitCodes.Success;
            });

        public int RunTransitiveReduction(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                if (!graph.IsDirected)
                {
                    throw CliException.Algorithm("The transitive reduction needs a directed graph.");
                }

                var directed = graph.DirectedGraph!;
                DirectedAdjacencyGraph<string, AttributedEdge> reduction;
                try
                {
                    reduction = directed.TransitiveReduction();
                }
                catch (InvalidOperationException)
                {
                    throw CliException.Algorithm(
                        "The graph has a cycle; run 'graph run condensation' to see its strongly connected components.",
                        CliHints.FindCycle(input));
                }

                var kept = new HashSet<AttributedEdge>(reduction.Edges, ReferenceEqualityComparer.Instance);
                var result = new TransitiveReductionPayload
                {
                    Kept = [.. reduction.Edges.Select(edge => new EdgePayload(edge.Source, edge.Target))],
                    Removed = [.. directed.Edges
                        .Where(edge => !kept.Contains(edge))
                        .Select(edge => new EdgePayload(edge.Source, edge.Target))],
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"keptCount: {result.Kept.Count}");
                _console.WriteLine($"removedCount: {result.Removed.Count}");
                foreach (var edge in result.Kept)
                {
                    _console.WriteLine($"{edge.Source} -> {edge.Target}");
                }

                foreach (var edge in result.Removed)
                {
                    _console.WriteLine($"{edge.Source} -> {edge.Target} (removed)");
                }

                return ExitCodes.Success;
            });
    }
}
