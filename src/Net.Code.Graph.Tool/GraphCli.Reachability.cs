using System.Text.Json;
using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        public int RunEulerian(string input, bool json) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var traversal = graph.IsDirected
                    ? graph.DirectedGraph!.EulerianTraversal()
                    : graph.UndirectedGraph!.EulerianTraversal();
                var result = new EulerianCommandResult
                {
                    InputDirected = graph.IsDirected,
                    HasEulerianPath = traversal.HasEulerianPath,
                    HasEulerianCircuit = traversal.HasEulerianCircuit,
                    Path = [.. traversal.VertexPath],
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"hasEulerianPath: {result.HasEulerianPath.ToString().ToLowerInvariant()}");
                _console.WriteLine($"hasEulerianCircuit: {result.HasEulerianCircuit.ToString().ToLowerInvariant()}");
                _console.WriteLine($"path: {string.Join(" -> ", result.Path)}");
                return ExitCodes.Success;
            });

        public int RunCondensation(string input, bool json) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var condensation = AsDirectedGraph(graph).Condensation();
                var result = new CondensationCommandResult
                {
                    InputDirected = graph.IsDirected,
                    Components = [.. condensation.Components.Select(component => (IReadOnlyList<string>)[.. component])],
                    Edges = [.. condensation.Graph.Edges.Select(edge => new CondensationCommandResult.Edge
                    {
                        Source = edge.Source,
                        Target = edge.Target,
                        EdgeCount = edge.Edges.Count,
                    })],
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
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

        public int RunTransitiveClosure(string input, bool json) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var directed = AsDirectedGraph(graph);
                var original = new HashSet<AttributedEdge>(directed.Edges, ReferenceEqualityComparer.Instance);
                var closure = directed.TransitiveClosure((source, target) => new AttributedEdge(source, target));
                var result = new TransitiveCommandResult
                {
                    InputDirected = graph.IsDirected,
                    Edges = [.. closure.Edges.Select(edge => new TransitiveCommandResult.Edge
                    {
                        Source = edge.Source,
                        Target = edge.Target,
                        Added = !original.Contains(edge),
                    })],
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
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

        public int RunTransitiveReduction(string input, bool json) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                if (!graph.IsDirected)
                {
                    throw new GraphDataException("The transitive reduction needs a directed graph.");
                }

                var directed = graph.DirectedGraph!;
                DirectedAdjacencyGraph<string, AttributedEdge> reduction;
                try
                {
                    reduction = directed.TransitiveReduction();
                }
                catch (InvalidOperationException)
                {
                    throw new GraphDataException("The graph has a cycle; run 'graph run condensation' to see its strongly connected components.");
                }

                var kept = new HashSet<AttributedEdge>(reduction.Edges, ReferenceEqualityComparer.Instance);
                var result = new TransitiveReductionCommandResult
                {
                    Kept = [.. reduction.Edges.Select(edge => new TransitiveCommandResult.Edge { Source = edge.Source, Target = edge.Target })],
                    Removed = [.. directed.Edges
                        .Where(edge => !kept.Contains(edge))
                        .Select(edge => new TransitiveCommandResult.Edge { Source = edge.Source, Target = edge.Target })],
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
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

    private sealed class EulerianCommandResult
    {
        public required bool InputDirected { get; init; }

        public required bool HasEulerianPath { get; init; }

        public required bool HasEulerianCircuit { get; init; }

        public required IReadOnlyList<string> Path { get; init; }
    }

    private sealed class CondensationCommandResult
    {
        public required bool InputDirected { get; init; }

        public required IReadOnlyList<IReadOnlyList<string>> Components { get; init; }

        public required IReadOnlyList<Edge> Edges { get; init; }

        public sealed class Edge
        {
            public required int Source { get; init; }

            public required int Target { get; init; }

            public required int EdgeCount { get; init; }
        }
    }

    private sealed class TransitiveCommandResult
    {
        public required bool InputDirected { get; init; }

        public required IReadOnlyList<Edge> Edges { get; init; }

        public sealed class Edge
        {
            public required string Source { get; init; }

            public required string Target { get; init; }

            [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
            public bool Added { get; init; }
        }
    }

    private sealed class TransitiveReductionCommandResult
    {
        public required IReadOnlyList<TransitiveCommandResult.Edge> Kept { get; init; }

        public required IReadOnlyList<TransitiveCommandResult.Edge> Removed { get; init; }
    }
}
