using System.Globalization;
using System.Text.Json;
using Cocona;
using Cocona.Builder;
using Net.Code.Graph.Algorithms.Tours;
using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    private static void AddHeuristicCommands(ICoconaCommandsBuilder run, CommandRuntime runtime, CancellationToken cancellationToken)
    {
        run.AddCommand(
                "tour",
                (string input, string? start = null, string? weightKey = null, bool json = false) =>
                    runtime.RunTour(input, start, weightKey, json, cancellationToken))
            .WithDescription("Find a short closed tour through every vertex of the undirected projection (traveling salesman heuristic).");

        run.AddCommand(
                "bisection",
                (string input, int? seed = null, string? weightKey = null, bool json = false) =>
                    runtime.RunBisection(input, seed, weightKey, json, cancellationToken))
            .WithDescription("Split the vertices of the undirected projection into two halves with few edges between them (Kernighan-Lin).");
    }

    private sealed partial class CommandRuntime
    {
        public int RunTour(string input, string? start, string? weightKey, bool json, CancellationToken cancellationToken) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var undirected = AsUndirectedGraph(graph);
                Func<AttributedEdge, double> weight = weightKey is null ? static _ => 1d : edge => ReadNonNegativeWeight(edge, weightKey);
                if (start is not null && !undirected.ContainsVertex(start))
                {
                    throw new GraphDataException($"Start vertex '{start}' was not found.");
                }

                TourResult<string, AttributedEdge> tour;
                try
                {
                    tour = start is null
                        ? undirected.ApproximateTravelingSalesmanTour(weight, cancellationToken)
                        : undirected.ApproximateTravelingSalesmanTour(start, weight, cancellationToken);
                }
                catch (InvalidOperationException exception)
                {
                    throw new GraphDataException(exception.Message);
                }

                var result = new TourCommandResult
                {
                    InputDirected = graph.IsDirected,
                    Order = [.. tour.Order],
                    Walk = [.. tour.Vertices],
                    Cost = tour.Cost,
                };
                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"cost: {result.Cost.ToString(CultureInfo.InvariantCulture)}");
                _console.WriteLine($"order: {string.Join(", ", result.Order)}");
                _console.WriteLine($"walk: {string.Join(" -> ", result.Walk)}");
                return ExitCodes.Success;
            });

        public int RunBisection(string input, int? seed, string? weightKey, bool json, CancellationToken cancellationToken) =>
            ExecuteCommon(() =>
            {
                var graph = LoadGraph(input);
                var undirected = AsUndirectedGraph(graph);
                var bisection = weightKey is null
                    ? undirected.KernighanLinBisection(seed, cancellationToken)
                    : undirected.KernighanLinBisection(edge => ReadNonNegativeWeight(edge, weightKey), seed, cancellationToken);
                var result = new BisectionCommandResult
                {
                    InputDirected = graph.IsDirected,
                    First = [.. bisection.First],
                    Second = [.. bisection.Second],
                    CutWeight = bisection.CutWeight,
                };
                if (json)
                {
                    _console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"cutWeight: {result.CutWeight.ToString(CultureInfo.InvariantCulture)}");
                _console.WriteLine($"first: {string.Join(", ", result.First)}");
                _console.WriteLine($"second: {string.Join(", ", result.Second)}");
                return ExitCodes.Success;
            });
    }

    private sealed class TourCommandResult
    {
        public required bool InputDirected { get; init; }

        public required IReadOnlyList<string> Order { get; init; }

        public required IReadOnlyList<string> Walk { get; init; }

        public required double Cost { get; init; }
    }

    private sealed class BisectionCommandResult
    {
        public required bool InputDirected { get; init; }

        public required IReadOnlyList<string> First { get; init; }

        public required IReadOnlyList<string> Second { get; init; }

        public required double CutWeight { get; init; }
    }
}
