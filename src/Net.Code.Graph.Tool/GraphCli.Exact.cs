using System.Globalization;
using Net.Code.Graph.Algorithms.Exact;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>The input and the limits of a command that runs an exact search.</summary>
    /// <param name="Input">The graph file.</param>
    /// <param name="TimeLimitSeconds">The value of <c>--time-limit</c>.</param>
    /// <param name="MaxSteps">The value of <c>--max-steps</c>, if any.</param>
    internal sealed record ExactRequest(string Input, double TimeLimitSeconds, int? MaxSteps)
    {
        /// <summary>The limits for the library.</summary>
        /// <exception cref="CliException">A limit is negative or not a number of seconds.</exception>
        public ExactSearchOptions ToOptions()
        {
            if (!(TimeLimitSeconds >= 0) || TimeLimitSeconds > TimeSpan.MaxValue.TotalSeconds / 2)
            {
                throw CliException.Usage("--time-limit must be a number of seconds, 0 or more.");
            }

            if (MaxSteps < 0)
            {
                throw CliException.Usage("--max-steps must be 0 or more.");
            }

            return new ExactSearchOptions { TimeLimit = TimeSpan.FromSeconds(TimeLimitSeconds), MaxSteps = MaxSteps };
        }
    }

    /// <summary>The words for a status in the output of <c>run hamiltonian-cycle</c>.</summary>
    internal static string StatusName(HamiltonianCycleStatus status) => status switch
    {
        HamiltonianCycleStatus.Found => "found",
        HamiltonianCycleStatus.DoesNotExist => "none",
        _ => "undecided",
    };

    internal sealed partial class CommandRuntime
    {
        public int RunMinimumColoring(Invocation invocation, ExactRequest request, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var options = request.ToOptions();
                var graph = LoadGraph(invocation, request.Input);
                var references = invocation.Verify ? EdgeReferenceMap.For(graph) : null;
                var undirected = AsUndirectedGraph(graph, references);
                ExactColoringResult<string> coloring;
                try
                {
                    coloring = undirected.MinimumColoring(options, cancellationToken);
                }
                catch (InvalidOperationException)
                {
                    throw CliException.Algorithm("A graph with a self-loop has no coloring: the vertex would need a color different from its own.");
                }

                var result = new MinimumColoringPayload
                {
                    InputDirected = graph.IsDirected,
                    Optimal = coloring.IsOptimal,
                    ColorCount = coloring.ColorCount,
                    LowerBound = coloring.LowerBound,
                    Colors = Sorted(coloring.Colors),
                    Clique = coloring.Clique,
                    Certificate = references is null ? null : new MinimumColoringCertificate(Sorted(coloring.Colors), coloring.Clique),
                    Verification = references is null ? null : VerificationPayload.From(coloring.Verify(undirected), references),
                };
                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                WriteBound(result.InputDirected, result.Optimal);
                _console.WriteLine($"colorCount: {result.ColorCount}");
                _console.WriteLine($"lowerBound: {result.LowerBound}");
                _console.WriteLine($"clique: {string.Join(", ", result.Clique)}");
                foreach (var entry in result.Colors)
                {
                    _console.WriteLine($"color: {entry.Key} -> {entry.Value}");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunHamiltonianCycle(Invocation invocation, ExactRequest request, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var options = request.ToOptions();
                var graph = LoadGraph(invocation, request.Input);
                var references = EdgeReferenceMap.For(graph);
                var cycle = graph.IsDirected
                    ? AsDirectedGraph(graph, references).HamiltonianCycle(options, cancellationToken)
                    : AsUndirectedGraph(graph, references).HamiltonianCycle(options, cancellationToken);
                var result = new HamiltonianCyclePayload
                {
                    InputDirected = graph.IsDirected,
                    Status = StatusName(cycle.Status),
                    Cycle = cycle.Vertices,
                    Edges = [.. cycle.Edges.Select(edge => references[edge])],
                };
                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"status: {result.Status}");
                if (cycle.Status == HamiltonianCycleStatus.Found)
                {
                    _console.WriteLine($"cycle: {string.Join(" -> ", result.Cycle)}");
                }

                return ExitCodes.Success;
            });

        public int RunOptimalTour(Invocation invocation, ExactRequest request, string? weightKey, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var options = request.ToOptions();
                var graph = LoadGraph(invocation, request.Input);
                Func<AttributedEdge, double> weight = weightKey is null ? static _ => 1d : edge => ReadNonNegativeWeight(edge, weightKey);
                ExactTourResult<string, AttributedEdge> exact;
                try
                {
                    exact = AsUndirectedGraph(graph).OptimalTravelingSalesmanTour(weight, options, cancellationToken);
                }
                catch (InvalidOperationException exception)
                {
                    throw CliException.Algorithm(exception.Message);
                }

                var result = new OptimalTourPayload
                {
                    InputDirected = graph.IsDirected,
                    Optimal = exact.IsOptimal,
                    Cost = exact.Tour.Cost,
                    LowerBound = exact.LowerBound,
                    Order = exact.Tour.Order,
                    Walk = exact.Tour.Vertices,
                };
                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                WriteBound(result.InputDirected, result.Optimal);
                _console.WriteLine($"cost: {result.Cost.ToString(CultureInfo.InvariantCulture)}");
                _console.WriteLine($"lowerBound: {result.LowerBound.ToString(CultureInfo.InvariantCulture)}");
                _console.WriteLine($"order: {string.Join(", ", result.Order)}");
                _console.WriteLine($"walk: {string.Join(" -> ", result.Walk)}");
                return ExitCodes.Success;
            });

        /// <summary>The first lines of an answer that may be the best so far rather than the best.</summary>
        private void WriteBound(bool inputDirected, bool optimal)
        {
            _console.WriteLine($"inputDirected: {inputDirected.ToString().ToLowerInvariant()}");
            _console.WriteLine($"optimal: {optimal.ToString().ToLowerInvariant()}");
        }
    }
}
