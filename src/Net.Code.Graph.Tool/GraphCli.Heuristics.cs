using System.Globalization;
using Net.Code.Graph.Algorithms.Tours;
using Net.Code.Graph.Serialization;

using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        public int RunTour(Invocation invocation, string input, string? start, string? weightKey, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var undirected = AsUndirectedGraph(graph);
                Func<AttributedEdge, double> weight = weightKey is null ? static _ => 1d : edge => ReadNonNegativeWeight(edge, weightKey);
                if (start is not null && !undirected.ContainsVertex(start))
                {
                    throw CliException.Algorithm($"Start vertex '{start}' was not found.", CliHints.UnknownVertex(input));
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
                    throw CliException.Algorithm(exception.Message);
                }

                var result = new TourPayload
                {
                    InputDirected = graph.IsDirected,
                    Order = [.. tour.Order],
                    Walk = [.. tour.Vertices],
                    Cost = tour.Cost,
                };
                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"cost: {result.Cost.ToString(CultureInfo.InvariantCulture)}");
                _console.WriteLine($"order: {string.Join(", ", result.Order)}");
                _console.WriteLine($"walk: {string.Join(" -> ", result.Walk)}");
                return ExitCodes.Success;
            });

        public int RunBisection(Invocation invocation, string input, int? seed, string? weightKey, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var undirected = AsUndirectedGraph(graph);
                var bisection = weightKey is null
                    ? undirected.KernighanLinBisection(seed, cancellationToken)
                    : undirected.KernighanLinBisection(edge => ReadNonNegativeWeight(edge, weightKey), seed, cancellationToken);
                var result = new BisectionPayload
                {
                    InputDirected = graph.IsDirected,
                    First = [.. bisection.First],
                    Second = [.. bisection.Second],
                    CutWeight = bisection.CutWeight,
                };
                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"cutWeight: {result.CutWeight.ToString(CultureInfo.InvariantCulture)}");
                _console.WriteLine($"first: {string.Join(", ", result.First)}");
                _console.WriteLine($"second: {string.Join(", ", result.Second)}");
                return ExitCodes.Success;
            });
    }
}
