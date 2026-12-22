using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Net.Code.Graph.Algorithms.Coloring;
using Net.Code.Graph.Algorithms.Exact;
using Net.Code.Graph.Algorithms.Flow;
using Net.Code.Graph.Algorithms.Matching;
using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Core;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>
    /// The commands whose payload <see cref="CheckPayload"/> checks: every command with a checker whose evidence is
    /// about one graph. <c>run assignment</c> reads a cost matrix and <c>run isomorphism</c> two graphs, so they are
    /// checked by running them with <c>--verify</c>.
    /// </summary>
    internal static ImmutableSortedSet<string> PayloadCheckableCommands =>
        field ??= VerifiableCommands.Except(["run assignment", "run isomorphism"]);

    /// <summary>
    /// Checks the evidence in a payload that a <c>run</c> command wrote with <c>--verify</c> against
    /// <paramref name="graph"/>, with the library's checkers. The payload's own <c>verification</c> is ignored: the
    /// result is rebuilt from its <c>certificate</c> field, and every edge reference must name an edge of the graph.
    /// </summary>
    /// <param name="graph">The graph the payload is about.</param>
    /// <param name="payload">The payload, as the command wrote it.</param>
    /// <param name="options">The command's option values by name without dashes, such as <c>weight-key</c>.</param>
    /// <returns>The command the payload is from, and what the checker found.</returns>
    /// <exception cref="ArgumentException">The payload is from a command without a checker, or has no certificate.</exception>
    internal static (string Command, VerificationPayload Verification) CheckPayload(
        GraphDocument graph,
        JsonObject payload,
        IReadOnlyDictionary<string, string> options)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(options);

        var command = payload["command"]?.GetValue<string>() ?? string.Empty;
        if (command == "solve")
        {
            throw CliException.Usage(
                "A 'solve' result carries no certificate: its 'verification' comes from the checker of the run it made.",
                "To check it apart, run the command in its 'choice.runCommand' with '--verify' and check that payload.");
        }

        if (!PayloadCheckableCommands.Contains(command))
        {
            throw CliException.Usage(
                $"The payload is from '{(command.Length == 0 ? "no command" : command)}', which 'verify' cannot check.",
                $"'verify' checks payloads of: {string.Join(", ", PayloadCheckableCommands)}.");
        }

        if (payload["certificate"] is not JsonObject certificate)
        {
            throw CliException.Usage(
                $"The '{command}' payload has no 'certificate'.",
                $"Run '{command}' with verify, which adds the certificate to its payload.");
        }

        var checker = new PayloadChecker(graph, payload, certificate, options);
        var verification = command switch
        {
            "run shortest-path" => checker.ShortestPath(),
            "run topological-sort" => checker.TopologicalSort(),
            "run components" => checker.Components(),
            "run maximal-matching" or "run bipartite-matching" => checker.Matching(),
            "run coloring" => checker.Coloring(),
            "run minimum-coloring" => checker.MinimumColoring(),
            "run bipartite" => checker.Bipartite(),
            "run spanning-tree" => checker.SpanningTree(),
            "run max-flow" => checker.MaxFlow(),
            "run all-pairs" => checker.AllPairs(),
            _ => throw new InvalidOperationException($"'{command}' has no payload checker."),
        };
        return (command, verification);
    }

    internal sealed partial class CommandRuntime
    {
        /// <summary>
        /// <c>graph verify</c>: reads the graph and a payload that a <c>run</c> command wrote with <c>--verify</c>, and
        /// checks the payload's certificate against the graph.
        /// </summary>
        public int Verify(Invocation invocation, string input, string payloadPath, string weightKey, string capacityKey) =>
            ExecuteCommon(invocation, () =>
            {
                if (IsStandardInput(input) && IsStandardInput(payloadPath))
                {
                    throw CliException.Usage("Only one of '--input' and '--payload' can read standard input.");
                }

                var text = IsStandardInput(payloadPath) ? _console.Input.ReadToEnd() : ReadInputFile(payloadPath, "--payload").Text;
                return VerifyPayloadText(invocation, input, text, weightKey, capacityKey);
            });

        /// <summary>
        /// <c>graph verify</c> with the payload as text, which the MCP server's <c>verify</c> tool holds in memory.
        /// </summary>
        public int VerifyPayloadText(Invocation invocation, string input, string text, string weightKey, string capacityKey) =>
            ExecuteCommon(invocation, () =>
            {
                JsonObject payload;
                try
                {
                    payload = JsonNode.Parse(text) as JsonObject
                        ?? throw CliException.Usage("The payload must be one JSON object, as a command writes with '--json'.");
                }
                catch (JsonException exception)
                {
                    throw CliException.Usage($"The payload is not JSON: {exception.Message}");
                }

                var graph = LoadGraph(invocation, input);
                var options = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["weight-key"] = weightKey,
                    ["capacity-key"] = capacityKey,
                };
                var (command, verification) = CheckPayload(graph, payload, options);
                if (invocation.Json)
                {
                    WriteJson(invocation, new VerifyPayload { VerifiedCommand = command, Verification = verification });
                    return ExitCodes.Success;
                }

                _console.WriteLine($"verifiedCommand: {command}");
                WriteVerification(verification);
                return ExitCodes.Success;
            });
    }

    /// <summary>
    /// Rebuilds a library result from a payload's evidence and runs its checker. Edge references that name no edge of
    /// the graph are reported as <c>missing-edge</c> violations, next to what the checker finds without them.
    /// </summary>
    private sealed class PayloadChecker(
        GraphDocument graph,
        JsonObject payload,
        JsonObject certificate,
        IReadOnlyDictionary<string, string> options)
    {
        private readonly List<ViolationPayload> _problems = [];


        public VerificationPayload ShortestPath()
        {
            var evidence = Read<ShortestPathCertificate>(certificate);
            var references = EdgeReferenceMap.For(graph);
            var directed = AsDirectedGraph(graph, references);
            var copies = Copies(directed.Edges, references);
            var weightKey = Option("weight-key");
            Func<AttributedEdge, double> weight = edge => ReadWeight(edge, weightKey);

            if (evidence.NegativeCycle.Count > 0)
            {
                var cycle = ResolveWalk(evidence.NegativeCycle, copies);
                var witness = new BellmanFordResult<string, AttributedEdge, double>(
                    EmptyPaths(directed, evidence.Source), [.. cycle.Select(edge => edge.Source).Distinct(StringComparer.Ordinal)], [.. cycle]);
                return Verdict(witness.Verify(directed, weight), references);
            }

            var topology = Topology<string, AttributedEdge>.Of(directed);
            var edgeIds = new Dictionary<AttributedEdge, int>(topology.EdgeCount, ReferenceEqualityComparer.Instance);
            for (var e = 0; e < topology.EdgeCount; e++)
            {
                edgeIds.Add(topology.Edges[e], e);
            }

            var cost = new double[topology.VertexCount];
            var parentEdge = new int[topology.VertexCount];
            var final = new bool[topology.VertexCount];
            parentEdge.AsSpan().Fill(-1);
            foreach (var (vertex, distance) in evidence.Distances)
            {
                var id = RequireVertex(topology, vertex);
                cost[id] = distance;
                final[id] = true;
            }

            foreach (var (vertex, reference) in evidence.ParentEdges)
            {
                if (Resolve(reference, copies, copy => copy.Target == vertex) is { } edge)
                {
                    parentEdge[RequireVertex(topology, vertex)] = edgeIds[edge];
                }
            }

            var paths = new ShortestPathResult<string, AttributedEdge, double>(topology, RequireVertex(topology, evidence.Source), cost, parentEdge, final);
            var result = evidence.Algorithm == "bellman-ford"
                ? new BellmanFordResult<string, AttributedEdge, double>(paths, [], []).Verify(directed, weight)
                : paths.Verify(directed, weight);
            CheckReportedDistance(paths);
            return Verdict(result, references);
        }

        public VerificationPayload TopologicalSort()
        {
            var evidence = Read<TopologicalSortCertificate>(certificate);
            if (!graph.IsDirected)
            {
                throw CliException.Usage("A topological sort is about a directed graph, and this graph is undirected.");
            }

            var sort = new TopologicalSortResult<string>(evidence.Order, evidence.Cycle.Distinct(StringComparer.Ordinal).ToArray(), evidence.Cycle);
            return Verdict(sort.Verify(graph.DirectedGraph!), EdgeReferenceMap.For(graph));
        }

        public VerificationPayload Components()
        {
            var evidence = Read<ComponentsCertificate>(certificate);
            var kind = payload["kind"]?.GetValue<string>() switch
            {
                "weak" => ComponentKind.Weak,
                "strong" => ComponentKind.Strong,
                var other => throw CliException.Usage($"The payload's 'kind' is '{other}'; it must be weak or strong."),
            };
            var components = Read<IReadOnlyList<IReadOnlyList<string>>>(payload["components"]);
            var references = EdgeReferenceMap.For(graph);
            var directed = AsDirectedGraph(graph, references);
            var found = new ConnectedComponentsResult<string>(components, evidence.ComponentOf);
            return Verdict(found.Verify(directed, kind), references);
        }

        public VerificationPayload Matching()
        {
            var evidence = Read<MatchingCertificate>(certificate);
            var references = EdgeReferenceMap.For(graph);
            var undirected = AsUndirectedGraph(graph, references);
            var copies = Copies(undirected.Edges, references);
            var edges = evidence.Matching
                .Select(reference => Resolve(reference, copies, static _ => true))
                .OfType<AttributedEdge>()
                .ToArray();
            var matched = edges.SelectMany(edge => new[] { edge.Source, edge.Target }).ToArray();
            var matching = new MatchingResult<string, AttributedEdge>(edges, matched, evidence.VertexCover);
            return Verdict(matching.Verify(undirected), references);
        }

        public VerificationPayload Coloring()
        {
            var evidence = Read<ColoringCertificate>(certificate);
            var references = EdgeReferenceMap.For(graph);
            var undirected = AsUndirectedGraph(graph, references);
            var colorCount = evidence.Colors.Count == 0 ? 0 : evidence.Colors.Values.Max() + 1;
            var coloring = new GraphColoringResult<string>(evidence.Colors, colorCount);
            return Verdict(coloring.Verify(undirected), references);
        }

        public VerificationPayload MinimumColoring()
        {
            var evidence = Read<MinimumColoringCertificate>(certificate);
            var references = EdgeReferenceMap.For(graph);
            var undirected = AsUndirectedGraph(graph, references);
            var colorCount = evidence.Colors.Count == 0 ? 0 : evidence.Colors.Values.Max() + 1;
            var coloring = new ExactColoringResult<string>(evidence.Colors, colorCount, evidence.Clique.Count, [.. evidence.Clique]);
            return Verdict(coloring.Verify(undirected), references);
        }

        public VerificationPayload Bipartite()
        {
            var evidence = Read<BipartiteCertificate>(certificate);
            var references = EdgeReferenceMap.For(graph);
            var undirected = AsUndirectedGraph(graph, references);
            var bipartition = new BipartitionResult<string>(evidence.OddCycle.Count == 0, evidence.Left, evidence.Right, evidence.OddCycle);
            return Verdict(bipartition.Verify(undirected), references);
        }

        public VerificationPayload SpanningTree()
        {
            var evidence = Read<SpanningTreeCertificate>(certificate);
            var references = EdgeReferenceMap.For(graph);
            var undirected = AsUndirectedGraph(graph, references);
            var weightKey = Option("weight-key");
            Func<AttributedEdge, double> weight = graph.Edges.Any(edge => edge.Attributes.ContainsKey(weightKey))
                ? edge => ReadWeight(edge, weightKey)
                : static _ => 1d;
            var copies = Copies(undirected.Edges, references);
            var edges = evidence.Forest
                .Select(reference => Resolve(reference, copies, static _ => true))
                .OfType<AttributedEdge>()
                .ToArray();
            var forest = new MinimumSpanningForestResult<string, AttributedEdge, double>(
                edges,
                Number(payload, "totalWeight"),
                (int)Number(payload, "componentCount"),
                graph.VertexCount);
            return Verdict(forest.Verify(undirected, weight), references);
        }

        public VerificationPayload MaxFlow()
        {
            var evidence = Read<MaxFlowCertificate>(certificate);
            if (!graph.IsDirected)
            {
                throw CliException.Usage("A maximum flow is about a directed graph, and this graph is undirected.");
            }

            var directed = graph.DirectedGraph!;
            var references = EdgeReferenceMap.For(graph);
            var copies = Copies(directed.Edges, references);
            var capacityKey = Option("capacity-key");
            Func<AttributedEdge, double> capacity = edge => ReadNonNegativeWeight(edge, capacityKey, "capacity");
            var flows = evidence.Flows
                .Select(flow => (Edge: Resolve(flow.Edge, copies, static _ => true), flow.Flow))
                .Where(flow => flow.Edge is not null)
                .Select(flow => new EdgeFlow<AttributedEdge>(flow.Edge!, flow.Flow))
                .ToArray();
            var sourceSide = evidence.SourceSide.ToHashSet(StringComparer.Ordinal);
            var sinkSide = graph.Vertices.Where(vertex => !sourceSide.Contains(vertex)).ToArray();
            var cut = graph.Edges.Where(edge => sourceSide.Contains(edge.Source) && !sourceSide.Contains(edge.Target)).ToArray();
            var flow = new MaxFlowResult<string, AttributedEdge>(
                Text(payload, "source"),
                Text(payload, "target"),
                Number(payload, "maxFlow"),
                flows,
                cut,
                [.. evidence.SourceSide],
                sinkSide);
            return Verdict(flow.Verify(directed, capacity), references);
        }

        public VerificationPayload AllPairs()
        {
            var evidence = Read<AllPairsCertificate>(certificate);
            var references = EdgeReferenceMap.For(graph);
            var directed = AsDirectedGraph(graph, references);
            var copies = Copies(directed.Edges, references);
            var weightKey = Option("weight-key");
            Func<AttributedEdge, double> weight = edge => ReadWeight(edge, weightKey);
            if (evidence.NegativeCycle.Count > 0)
            {
                var cycle = ResolveWalk(evidence.NegativeCycle, copies);
                var witness = new AllPairsShortestPathResult<string, AttributedEdge, double>(
                    _ => -1, StringComparer.Ordinal, [], [], [], [], [], [], hasNegativeCycle: true, [.. cycle]);
                return Verdict(witness.Verify(directed, weight), references);
            }

            var vertices = Read<IReadOnlyList<string>>(payload["vertices"]).ToArray();
            var distances = Read<IReadOnlyList<IReadOnlyList<double?>>>(payload["distances"]);
            var n = vertices.Length;
            var indexOf = vertices.Select((vertex, index) => (vertex, index)).ToDictionary(pair => pair.vertex, pair => pair.index, StringComparer.Ordinal);
            foreach (var vertex in vertices)
            {
                RequireVertex(Topology<string, AttributedEdge>.Of(directed), vertex);
            }

            // The first edge of each cell, as the copy that leaves the cell's row vertex.
            var firstEdges = new List<AttributedEdge>();
            var next = new int[n * n];
            var distance = new double[n * n];
            var reachable = new bool[n * n];
            next.AsSpan().Fill(-1);
            for (var row = 0; row < n; row++)
            {
                distance[(row * n) + row] = 0d;
                reachable[(row * n) + row] = true;
                for (var column = 0; column < n; column++)
                {
                    if (row == column || row >= distances.Count || column >= distances[row].Count || distances[row][column] is not { } d)
                    {
                        continue;
                    }

                    var cell = (row * n) + column;
                    distance[cell] = d;
                    reachable[cell] = true;
                    var position = row < evidence.FirstEdge.Count && column < evidence.FirstEdge[row].Count ? evidence.FirstEdge[row][column] : null;
                    if (position is not { } at || at < 0 || at >= evidence.Edges.Count)
                    {
                        _problems.Add(new ViolationPayload("missing-parent", $"The certificate has no first edge from '{vertices[row]}' to '{vertices[column]}'.", [vertices[row], vertices[column]], []));
                        reachable[cell] = false;
                        continue;
                    }

                    var source = vertices[row];
                    if (Resolve(evidence.Edges[at], copies, copy => copy.Source == source) is { } edge)
                    {
                        next[cell] = firstEdges.Count;
                        firstEdges.Add(edge);
                    }
                    else
                    {
                        reachable[cell] = false;
                    }
                }
            }

            var table = new AllPairsShortestPathResult<string, AttributedEdge, double>(
                vertex => indexOf.GetValueOrDefault(vertex, -1),
                StringComparer.Ordinal,
                vertices,
                [.. firstEdges],
                [.. firstEdges.Select(edge => indexOf.GetValueOrDefault(edge.Target, -1))],
                distance,
                reachable,
                next,
                hasNegativeCycle: false,
                []);
            return Verdict(table.Verify(directed, weight), references);
        }

        /// <summary>The value of a command option, or its default from the command tree.</summary>
        private string Option(string name) =>
            options.TryGetValue(name, out var value)
                ? value
                : throw new InvalidOperationException($"The option '{name}' has no value or default.");

        /// <summary>
        /// The verdict of the checker with the problems found while rebuilding the result appended; a payload whose
        /// reported answer disagrees with its certificate is caught here too.
        /// </summary>
        private VerificationPayload Verdict(VerificationResult<string, AttributedEdge> result, IReadOnlyDictionary<AttributedEdge, EdgeReference> references) =>
            VerificationPayload.From(result, references, _problems);

        /// <summary>
        /// The edge a reference names: in the graph's own edge list, and then the copy of it in the graph the command
        /// works on that <paramref name="pick"/> accepts; <see langword="null"/>, with a <c>missing-edge</c> violation,
        /// when there is none.
        /// </summary>
        private AttributedEdge? Resolve(EdgeReference reference, ILookup<int, AttributedEdge> copies, Func<AttributedEdge, bool> pick)
        {
            var edges = graph.Edges;
            if (reference.Index >= 0 && reference.Index < edges.Count && SameEnds(edges[reference.Index], reference) &&
                copies[reference.Index].FirstOrDefault(pick) is { } copy)
            {
                return copy;
            }

            _problems.Add(new ViolationPayload(
                "missing-edge",
                $"The certificate names the edge {reference.Source} -> {reference.Target} at position {reference.Index}, which the graph does not have there.",
                [reference.Source, reference.Target],
                [reference]));
            return null;
        }

        /// <summary>The edges of a closed walk, each the copy that leaves where the previous one ended.</summary>
        private List<AttributedEdge> ResolveWalk(IReadOnlyList<EdgeReference> walk, ILookup<int, AttributedEdge> copies)
        {
            var edges = new List<AttributedEdge>();
            string? at = null;
            foreach (var reference in walk)
            {
                var from = at;
                if (Resolve(reference, copies, copy => from is null ? copy.Source == reference.Source : copy.Source == from) is { } edge)
                {
                    edges.Add(edge);
                    at = edge.Target;
                }
            }

            return edges;
        }

        /// <summary>The edges of the graph a command works on, by the position in the file of the edge each one copies.</summary>
        private static ILookup<int, AttributedEdge> Copies(IEnumerable<AttributedEdge> edges, IReadOnlyDictionary<AttributedEdge, EdgeReference> references) =>
            edges.ToLookup(edge => references[edge].Index);

        private bool SameEnds(AttributedEdge edge, EdgeReference reference) =>
            (edge.Source == reference.Source && edge.Target == reference.Target) ||
            (!graph.IsDirected && edge.Source == reference.Target && edge.Target == reference.Source);

        /// <summary>A path-cost violation when the payload's reported answer disagrees with the distance its certificate proves.</summary>
        private void CheckReportedDistance(ShortestPathResult<string, AttributedEdge, double> paths)
        {
            var target = Text(payload, "target");
            var reported = payload["reachable"]?.GetValue<bool>() ?? false;
            var certified = paths.TryGetDistance(target, out var distance);
            var message = (reported, certified) switch
            {
                (true, false) => $"The payload reaches '{target}', but its certificate does not.",
                (false, true) => $"The payload does not reach '{target}', but its certificate reaches it at distance {Format(distance)}.",
                (true, true) when payload["distance"]?.GetValue<double>() is not { } claimed || !SameCost(claimed, distance) =>
                    $"The payload's distance to '{target}' is {payload["distance"]?.ToJsonString() ?? "missing"}, but its certificate proves {Format(distance)}.",
                _ => null,
            };
            if (message is not null)
            {
                _problems.Add(new ViolationPayload(VerificationPayload.PathCostKind, message, [target], []));
            }
        }

        private static ShortestPathResult<string, AttributedEdge, double> EmptyPaths(DirectedAdjacencyGraph<string, AttributedEdge> directed, string source)
        {
            var topology = Topology<string, AttributedEdge>.Of(directed);
            var n = topology.VertexCount;
            return new ShortestPathResult<string, AttributedEdge, double>(topology, topology.TryGetId(source, out var id) ? id : 0, new double[n], new int[n], new bool[n]);
        }

        private static int RequireVertex(Topology<string, AttributedEdge> topology, string vertex) =>
            topology.TryGetId(vertex, out var id)
                ? id
                : throw CliException.Usage($"The certificate names the vertex '{vertex}', which is not in the graph.");

        private static string Text(JsonObject node, string name) =>
            node[name]?.GetValue<string>() ?? throw CliException.Usage($"The payload has no '{name}'.");

        private static double Number(JsonObject node, string name) =>
            node[name]?.GetValue<double>() ?? throw CliException.Usage($"The payload has no '{name}'.");

        private static T Read<T>(JsonNode? node)
        {
            var typeInfo = (JsonTypeInfo<T>)GraphCliJsonContext.Default.GetTypeInfo(typeof(T))!;
            try
            {
                return node.Deserialize(typeInfo) ?? throw CliException.Usage($"The payload has no {typeof(T).Name}.");
            }
            catch (JsonException exception)
            {
                throw CliException.Usage($"The payload's certificate does not have the shape its command writes: {exception.Message}");
            }
        }
    }
}
