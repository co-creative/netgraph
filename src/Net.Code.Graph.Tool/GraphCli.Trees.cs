using System.Text.Json;
using Cocona;
using Cocona.Builder;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    private static void AddTreeCommands(ICoconaCommandsBuilder run, CommandRuntime runtime)
    {
        run.AddCommand(
                "lowest-common-ancestor",
                (string input, string root, string first, string second, bool json = false) =>
                    runtime.RunLowestCommonAncestor(input, root, first, second, json))
            .WithDescription("Find the deepest vertex that has two given vertices below it, in the tree below a root.");

        run.AddCommand(
                "random-walk",
                (string input, string start, int steps = 10, int? seed = null, string? weightKey = null, bool json = false) =>
                    runtime.RunRandomWalk(input, start, steps, seed, weightKey, json))
            .WithDescription("Walk from a vertex along randomly chosen edges, optionally in proportion to an edge weight.");
    }

    private sealed partial class CommandRuntime
    {
        public int RunRandomWalk(string input, string start, int steps, int? seed, string? weightKey, bool json) =>
            ExecuteCommon(() =>
            {
                if (steps < 0)
                {
                    throw new CliUsageException("--steps must not be negative.");
                }

                var graph = LoadGraph(input);
                if (!graph.Vertices.Contains(start, StringComparer.Ordinal))
                {
                    throw new GraphDataException($"Start vertex '{start}' was not found.");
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

                var result = new RandomWalkCommandResult { Start = start, Steps = walk.Count - 1, Vertices = [.. walk] };
                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    return ExitCodes.Success;
                }

                _console.WriteLine($"start: {result.Start}");
                _console.WriteLine($"steps: {result.Steps}");
                _console.WriteLine($"walk: {string.Join(" -> ", result.Vertices)}");
                return ExitCodes.Success;
            });

        public int RunLowestCommonAncestor(string input, string root, string first, string second, bool json) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                foreach (var (vertex, role) in new[] { (root, "Root"), (first, "First"), (second, "Second") })
                {
                    if (!graph.Vertices.Contains(vertex, StringComparer.Ordinal))
                    {
                        throw new GraphDataException($"{role} vertex '{vertex}' was not found.");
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
                    throw new GraphDataException(exception.Message);
                }

                var result = new LowestCommonAncestorCommandResult
                {
                    Root = root,
                    First = first,
                    Second = second,
                    Ancestor = answer.TryGetAncestor(0, out var ancestor) ? ancestor : null,
                };

                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    return ExitCodes.Success;
                }

                _console.WriteLine($"root: {result.Root}");
                _console.WriteLine($"pair: {result.First}, {result.Second}");
                _console.WriteLine(result.Ancestor is null ? "ancestor: none (a vertex is not below the root)" : $"ancestor: {result.Ancestor}");
                return ExitCodes.Success;
            });
    }

    private sealed class LowestCommonAncestorCommandResult
    {
        public required string Root { get; init; }

        public required string First { get; init; }

        public required string Second { get; init; }

        public required string? Ancestor { get; init; }
    }

    private sealed class RandomWalkCommandResult
    {
        public required string Start { get; init; }

        public required int Steps { get; init; }

        public required IReadOnlyList<string> Vertices { get; init; }
    }
}
