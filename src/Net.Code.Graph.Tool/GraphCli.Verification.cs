using System.Collections.Immutable;
using System.Globalization;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>
    /// The <c>run</c> commands whose result has a checker, which <c>--verify</c> runs. The others accept the option
    /// without showing it in help, and refuse it with a usage error.
    /// </summary>
    internal static ImmutableSortedSet<string> VerifiableCommands { get; } = ImmutableSortedSet.Create(
        StringComparer.Ordinal,
        "run all-pairs",
        "run assignment",
        "run bipartite",
        "run bipartite-matching",
        "run coloring",
        "run components",
        "run isomorphism",
        "run max-flow",
        "run maximal-matching",
        "run minimum-coloring",
        "run shortest-path",
        "run spanning-tree",
        "run topological-sort");

    /// <summary>The relative tolerance of the tool's own cost comparison, the library checkers' default.</summary>
    private const double CostTolerance = 1e-9;

    /// <summary>Fails with a usage error when <c>--verify</c> is given to a command that has no checker.</summary>
    private static void RequireChecker(Invocation invocation)
    {
        if (invocation.Verify && !VerifiableCommands.Contains(invocation.Command))
        {
            throw CliException.Usage($"'{invocation.Command}' has no checker for '--verify'.", CliHints.Verify);
        }
    }

    /// <summary>The certificate of a single-source run: the distance to and the parent edge of every reached vertex.</summary>
    private static ShortestPathCertificate SingleSourceCertificate(
        string algorithm,
        ShortestPathResult<string, AttributedEdge, double> result,
        IReadOnlyDictionary<AttributedEdge, EdgeReference> references)
    {
        var parentEdges = ImmutableSortedDictionary.CreateBuilder<string, EdgeReference>(StringComparer.Ordinal);
        foreach (var vertex in result.Distances.Keys)
        {
            if (result.TryGetParentEdge(vertex, out var edge))
            {
                parentEdges.Add(vertex, references[edge]);
            }
        }

        return new ShortestPathCertificate
        {
            Algorithm = algorithm,
            Source = result.Source,
            Distances = Sorted(result.Distances),
            ParentEdges = parentEdges.ToImmutable(),
            NegativeCycle = [],
        };
    }

    /// <summary>
    /// Certifies the answer of a path-only algorithm (<c>astar</c>, <c>bidirectional</c>): a full Dijkstra run from the
    /// source gives the certificate, its checker proves it, and the reported answer must agree with the certified
    /// distance to the target.
    /// </summary>
    private static ShortestPathPayload CertifyPathOnly(
        ShortestPathPayload payload,
        DirectedAdjacencyGraph<string, AttributedEdge> graph,
        Func<AttributedEdge, double> weight,
        IReadOnlyDictionary<AttributedEdge, EdgeReference> references)
    {
        var certified = graph.Dijkstra(payload.Source, weight);
        var target = payload.Target;
        var reachable = certified.TryGetDistance(target, out var distance);
        ViolationPayload[] disagreement = (payload.Reachable, reachable) switch
        {
            (true, false) => [PathCost(target, $"The reported path reaches '{target}', but the certificate does not reach it.")],
            (false, true) => [PathCost(target, $"No path to '{target}' was reported, but the certificate reaches it at distance {Format(distance)}.")],
            (true, true) when !SameCost(payload.Distance!.Value, distance) =>
                [PathCost(target, $"The reported path to '{target}' costs {Format(payload.Distance!.Value)}, but the certified distance is {Format(distance)}.")],
            _ => [],
        };

        return payload with
        {
            Certificate = SingleSourceCertificate("dijkstra", certified, references),
            Verification = VerificationPayload.From(certified.Verify(graph, weight), references, disagreement),
        };

        static ViolationPayload PathCost(string target, string message) =>
            new(VerificationPayload.PathCostKind, message, [target], []);
    }

    private static bool SameCost(double first, double second) =>
        Math.Abs(first - second) <= CostTolerance * Math.Max(1d, Math.Max(Math.Abs(first), Math.Abs(second)));

    private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>The edge references of the file edges, sorted by their position in the file.</summary>
    private static EdgeReference[] ReferencesInFileOrder(IEnumerable<AttributedEdge> edges, IReadOnlyDictionary<AttributedEdge, EdgeReference> references) =>
        [.. edges.Select(edge => references[edge]).OrderBy(reference => reference.Index)];
}
