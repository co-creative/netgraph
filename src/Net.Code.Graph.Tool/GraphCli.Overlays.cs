using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Json;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>A result to draw over its graph: the <c>run</c> command that wrote it, its payload and its verdict.</summary>
    /// <param name="Command">The <c>run</c> command, such as <c>run shortest-path</c>; for a <c>solve</c> payload, the command it ran.</param>
    /// <param name="Payload">The payload of that command.</param>
    /// <param name="Verification">The verdict of its checker, or <see langword="null"/>.</param>
    internal sealed record ResultSource(string Command, CliPayload Payload, VerificationPayload? Verification);

    /// <summary>
    /// Turns the JSON payloads of <c>graph run</c> and <c>graph solve</c> into overlays of the graph they were computed
    /// on, one mapping per payload record. Edge references resolve by their <c>index</c>, and 1.0 fields that name
    /// only end vertices mark every edge between them.
    /// </summary>
    internal static class ResultOverlays
    {
        /// <summary>The <c>run</c> commands whose payload has an overlay, sorted.</summary>
        public static ImmutableSortedSet<string> Commands { get; } = ImmutableSortedSet.Create(
            StringComparer.Ordinal,
            "run bipartite",
            "run bipartite-matching",
            "run bisection",
            "run bridges",
            "run cliques",
            "run coloring",
            "run communities",
            "run components",
            "run condensation",
            "run cut-vertices",
            "run eulerian",
            "run hamiltonian-cycle",
            "run k-shortest-paths",
            "run lowest-common-ancestor",
            "run max-flow",
            "run maximal-matching",
            "run minimum-coloring",
            "run optimal-tour",
            "run random-tree",
            "run random-walk",
            "run shortest-path",
            "run spanning-tree",
            "run topological-sort",
            "run tour",
            "run transitive-reduction",
            "run traversal",
            "run vertex-cover");

        /// <summary>The usage error for a command without an overlay, listing the commands that have one.</summary>
        public static Exception Unsupported(string command) =>
            CliException.Usage($"'{command}' has no overlay. These commands have one: {string.Join(", ", Commands)}, and 'solve' when it runs one of them.");

        /// <summary>The result a payload of this run describes, with its own verdict.</summary>
        public static ResultSource From(CliPayload payload) =>
            new(payload.Command, payload, (payload as IVerifiedPayload)?.Verification);

        /// <summary>
        /// Reads a payload written by <c>graph run … --json</c> or <c>graph solve … --json</c>; <paramref name="origin"/>
        /// names where it came from in errors.
        /// </summary>
        public static ResultSource Parse(string json, string origin)
        {
            JsonObject payload;
            try
            {
                payload = JsonNode.Parse(json) as JsonObject ?? throw new JsonException("The text is not a JSON object.");
            }
            catch (JsonException exception)
            {
                throw CliException.Usage($"'{origin}' is not a JSON payload of 'graph run' or 'graph solve': {exception.Message}");
            }

            try
            {
                return Read(payload, origin);
            }
            catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException or IndexOutOfRangeException)
            {
                throw CliException.Usage($"'{origin}' does not match the schema of a 'graph run' or 'graph solve' result: {exception.Message}");
            }
        }

        private static ResultSource Read(JsonObject payload, string origin)
        {
            if (payload["schemaVersion"] is not JsonValue version || !version.TryGetValue<int>(out var number) || number != CliPayload.CurrentSchemaVersion)
            {
                throw CliException.Usage($"'{origin}' is not a payload of schema version {CliPayload.CurrentSchemaVersion}; write it with 'graph run … --json'.");
            }

            var command = payload["command"]?.GetValue<string>() ?? string.Empty;
            if (payload.ContainsKey("error"))
            {
                throw CliException.Usage($"'{origin}' is the error payload of '{command}', not a result.");
            }

            if (command == "solve")
            {
                var solve = Deserialize<SolvePayload>(payload, origin);
                if (solve.Result is null)
                {
                    throw CliException.Usage($"'{origin}' was written with '--explain-only', so it holds no result to show.");
                }

                var words = solve.Choice.RunCommand.Split(' ');
                var run = $"{words[1]} {words[2]}";
                RequireSupported(run);
                var result = (CliPayload)solve.Result.Deserialize(CliSchemas.PayloadType(run)!, GraphCliJsonContext.Default)!;
                return new(run, result with { Command = run }, solve.Verification);
            }

            RequireSupported(command);
            return From((CliPayload)Deserialize(payload, CliSchemas.PayloadType(command)!, origin));
        }

        /// <summary>The overlay of a result on the graph it was computed on.</summary>
        /// <exception cref="CliException">The result names a vertex or edge that the graph doesn't have.</exception>
        public static GraphOverlay<string, AttributedEdge> ToOverlay(ResultSource source, string name, GraphDocument graph)
        {
            var marks = new Marks(graph, name) { Verdict = source.Verification };
            return source.Payload switch
            {
                ShortestPathPayload payload => ShortestPath(marks, payload),
                KShortestPathsPayload payload => marks.Overlay(
                    GraphOverlayKind.Path,
                    payload.Paths.SelectMany(path => path.Path),
                    payload.Paths.SelectMany(path => marks.Walk(path.Path, closed: false))),
                TraversalPayload payload => marks.Overlay(GraphOverlayKind.Highlight, payload.VisitOrder, [], labels: Positions(payload.VisitOrder)),
                TopologicalSortPayload payload => TopologicalSort(marks, payload),
                ComponentsPayload payload => marks.Partition(payload.Components),
                CutVerticesPayload payload => marks.Overlay(GraphOverlayKind.Highlight, payload.Vertices, []),
                BridgesPayload payload => marks.Overlay(GraphOverlayKind.Highlight, [], payload.Bridges.SelectMany(edge => marks.Between(edge.Source, edge.Target, anyDirection: true))),
                MaximalMatchingPayload payload => marks.Overlay(
                    GraphOverlayKind.Highlight,
                    [],
                    payload.Certificate is { } certificate
                        ? certificate.Matching.Select(marks.Edge)
                        : payload.Edges.SelectMany(edge => marks.Between(edge.Source, edge.Target, anyDirection: true))),
                ColoringPayload payload => marks.Partition(payload.Colors.GroupBy(pair => pair.Value).OrderBy(group => group.Key).Select(group => group.Select(pair => pair.Key))),
                MinimumColoringPayload payload => marks.Partition(payload.Colors.GroupBy(pair => pair.Value).OrderBy(group => group.Key).Select(group => group.Select(pair => pair.Key))),
                HamiltonianCyclePayload payload => marks.Overlay(GraphOverlayKind.Cycle, payload.Cycle, payload.Edges.Select(marks.Edge)),
                OptimalTourPayload payload => marks.Overlay(GraphOverlayKind.Cycle, payload.Order, marks.Walk(payload.Walk, closed: false, anyDirection: !payload.InputDirected)),
                CommunitiesPayload payload => marks.Partition(payload.Communities),
                BipartitePayload payload => payload.IsBipartite
                    ? marks.Partition([payload.Left, payload.Right])
                    : marks.Overlay(GraphOverlayKind.Cycle, payload.OddCycle, marks.Walk(payload.OddCycle, closed: true, anyDirection: true)),
                CliquesPayload payload => marks.Partition(payload.Cliques),
                VertexCoverPayload payload => marks.Overlay(GraphOverlayKind.Highlight, payload.Vertices, []),
                TourPayload payload => marks.Overlay(GraphOverlayKind.Cycle, payload.Order, marks.Walk(payload.Walk, closed: false, anyDirection: !payload.InputDirected)),
                BisectionPayload payload => marks.Overlay(
                    GraphOverlayKind.Cut,
                    [],
                    marks.Crossing(payload.First),
                    groups: [payload.First, payload.Second]),
                EulerianPayload payload => marks.Overlay(GraphOverlayKind.Path, payload.Path, marks.Walk(payload.Path, closed: false)),
                CondensationPayload payload => marks.Partition(payload.Components),
                TransitiveReductionPayload payload => marks.Overlay(GraphOverlayKind.Highlight, [], payload.Kept.SelectMany(edge => marks.Between(edge.Source, edge.Target))),
                LowestCommonAncestorPayload payload => LowestCommonAncestor(marks, payload),
                RandomWalkPayload payload => marks.Overlay(GraphOverlayKind.Path, payload.Vertices, marks.Walk(payload.Vertices, closed: false)),
                MaxFlowPayload payload => marks.Overlay(
                    GraphOverlayKind.Cut,
                    [],
                    payload.MinCut.Edges.Select(marks.Edge),
                    groups: [payload.MinCut.SourceSide, payload.MinCut.SinkSide]),
                RandomTreePayload payload => marks.Overlay(GraphOverlayKind.Highlight, [], payload.Edges.Select(marks.Edge)),
                SpanningTreePayload payload => marks.Overlay(GraphOverlayKind.Highlight, [], payload.Edges.Select(marks.Edge)),
                BipartiteMatchingPayload payload => marks.Overlay(
                    GraphOverlayKind.Highlight,
                    [],
                    payload.Edges.Select(marks.Edge),
                    groups: [payload.Left, payload.Right]),
                _ => throw Unsupported(source.Command),
            };
        }

        /// <summary>
        /// The overlay of <c>graph view --highlight</c>: vertex names and edges written <c>a-&gt;b</c> or <c>a--b</c>,
        /// separated by commas. <c>a--b</c>, and any edge of an undirected graph, matches either way round.
        /// </summary>
        public static GraphOverlay<string, AttributedEdge> Highlight(string items, string name, GraphDocument graph)
        {
            var marks = new Marks(graph, name, "--highlight");
            var vertices = new List<string>();
            var edges = new List<AttributedEdge>();
            foreach (var item in items.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var (separator, anyDirection) = item.Contains("->", StringComparison.Ordinal) ? ("->", false) : ("--", true);
                var ends = item.Split(separator, 2, StringSplitOptions.TrimEntries);
                if (ends.Length == 1)
                {
                    vertices.Add(marks.Vertex(item));
                    continue;
                }

                var found = marks.Between(marks.Vertex(ends[0]), marks.Vertex(ends[1]), anyDirection).ToArray();
                if (found.Length == 0)
                {
                    throw CliException.Usage($"--highlight names the edge '{item}', which the graph doesn't contain.");
                }

                edges.AddRange(found);
            }

            if (vertices.Count == 0 && edges.Count == 0)
            {
                throw CliException.Usage("--highlight needs vertex names or edges such as 'A->B', separated by commas.");
            }

            return marks.Overlay(GraphOverlayKind.Highlight, vertices, edges);
        }

        private static void RequireSupported(string command)
        {
            if (!Commands.Contains(command))
            {
                throw Unsupported(command);
            }
        }

        private static T Deserialize<T>(JsonObject payload, string origin) => (T)Deserialize(payload, typeof(T), origin);

        private static object Deserialize(JsonObject payload, Type type, string origin)
        {
            try
            {
                return payload.Deserialize(type, GraphCliJsonContext.Default)!;
            }
            catch (JsonException exception)
            {
                throw CliException.Usage($"'{origin}' does not match the schema of '{payload["command"]}': {exception.Message}");
            }
        }

        /// <summary>
        /// The path with the distance to each vertex when a certificate gives them, and the parent edges along the path
        /// when they lead there; a negative cycle as its edges in order, or its vertices when there is no certificate.
        /// </summary>
        private static GraphOverlay<string, AttributedEdge> ShortestPath(Marks marks, ShortestPathPayload payload)
        {
            var certificate = payload.Certificate;
            if (payload.HasNegativeCycle)
            {
                return certificate is { NegativeCycle.Count: > 0 }
                    ? marks.Overlay(GraphOverlayKind.Cycle, certificate.NegativeCycle.Select(edge => edge.Source), certificate.NegativeCycle.Select(marks.Edge))
                    : marks.Overlay(GraphOverlayKind.Highlight, payload.NegativeCycleVertices, []);
            }

            if (!payload.Reachable)
            {
                return marks.Overlay(GraphOverlayKind.Path, [payload.Source, payload.Target], []);
            }

            var path = payload.Path;
            var parents = certificate?.ParentEdges;
            var chained = parents is not null && Enumerable.Range(1, path.Count - 1).All(i => parents.TryGetValue(path[i], out var parent) && marks.Joins(parent, path[i - 1], path[i]));
            var edges = chained
                ? Enumerable.Range(1, path.Count - 1).Select(i => marks.Edge(parents![path[i]]))
                : marks.Walk(path, closed: false);
            var labels = certificate is null
                ? new Dictionary<string, string> { [payload.Source] = "0", [payload.Target] = Format(payload.Distance!.Value) }
                : path.Where(certificate.Distances.ContainsKey).ToDictionary(vertex => vertex, vertex => Format(certificate.Distances[vertex]));
            return marks.Overlay(GraphOverlayKind.Path, path, edges, labels: labels);
        }

        /// <summary>
        /// The order as positions, or the cycle: in order with a certificate; otherwise the vertices on cycles, as 1.0
        /// lists them sorted, with the edges among them.
        /// </summary>
        private static GraphOverlay<string, AttributedEdge> TopologicalSort(Marks marks, TopologicalSortPayload payload)
        {
            if (!payload.HasCycle)
            {
                return marks.Overlay(GraphOverlayKind.Highlight, payload.Order, [], labels: Positions(payload.Order));
            }

            return payload.Certificate is { Cycle.Count: > 0 } certificate
                ? marks.Overlay(GraphOverlayKind.Cycle, certificate.Cycle, marks.Walk(certificate.Cycle, closed: true))
                : marks.Overlay(GraphOverlayKind.Highlight, payload.CycleVertices, marks.Among(payload.CycleVertices));
        }

        private static GraphOverlay<string, AttributedEdge> LowestCommonAncestor(Marks marks, LowestCommonAncestorPayload payload)
        {
            var labels = new Dictionary<string, string>(StringComparer.Ordinal) { [payload.First] = "first", [payload.Second] = "second" };
            if (payload.Ancestor is { } ancestor)
            {
                labels[ancestor] = labels.TryGetValue(ancestor, out var role) ? $"{role}, ancestor" : "ancestor";
            }

            return marks.Overlay(GraphOverlayKind.Highlight, labels.Keys, [], labels: labels);
        }

        private static Dictionary<string, string> Positions(IReadOnlyList<string> order) =>
            order.Select((vertex, i) => (vertex, i)).ToDictionary(pair => pair.vertex, pair => (pair.i + 1).ToString(CultureInfo.InvariantCulture), StringComparer.Ordinal);

        private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        /// <summary>Resolves the vertices and edges a payload names against the graph, failing with a usage error.</summary>
        private sealed class Marks(GraphDocument graph, string name, string origin = "The result")
        {
            private readonly HashSet<string> _vertices = new(graph.Vertices, StringComparer.Ordinal);
            private Dictionary<(string, string), List<AttributedEdge>>? _pairs;

            /// <summary>The verdict every overlay made here carries, or <see langword="null"/>.</summary>
            public VerificationPayload? Verdict { get; init; }

            public string Vertex(string vertex) =>
                _vertices.Contains(vertex)
                    ? vertex
                    : throw CliException.Usage($"{origin} names the vertex '{vertex}', which the graph doesn't contain; was it written for another graph?");

            /// <summary>Whether the reference leads from one vertex to the other: as written, or either way round in an undirected graph.</summary>
            public bool Joins(EdgeReference reference, string from, string to) =>
                (reference.Source == from && reference.Target == to) || (!graph.IsDirected && reference.Source == to && reference.Target == from);

            /// <summary>The edge at the reference's position in the input, which must join the same vertices.</summary>
            public AttributedEdge Edge(EdgeReference reference)
            {
                var edges = graph.Edges;
                if (reference.Index < 0 || reference.Index >= edges.Count || edges[reference.Index].Source != reference.Source || edges[reference.Index].Target != reference.Target)
                {
                    throw CliException.Usage(
                        $"{origin} names edge {reference.Index} as '{reference.Source}' -> '{reference.Target}', which is not that edge of the graph; was it written for another graph?");
                }

                return edges[reference.Index];
            }

            /// <summary>Every edge from <paramref name="from"/> to <paramref name="to"/>, or either way round when the graph is undirected or <paramref name="anyDirection"/> is set.</summary>
            public IEnumerable<AttributedEdge> Between(string from, string to, bool anyDirection = false)
            {
                _pairs ??= IndexPairs();
                var forward = _pairs.GetValueOrDefault((Vertex(from), Vertex(to))) ?? [];
                return anyDirection || !graph.IsDirected
                    ? forward.Concat(from == to ? [] : _pairs.GetValueOrDefault((to, from)) ?? [])
                    : forward;
            }

            /// <summary>The edges between consecutive vertices of a walk, and from the last to the first when closed.</summary>
            public IEnumerable<AttributedEdge> Walk(IReadOnlyList<string> walk, bool closed, bool anyDirection = false)
            {
                var steps = walk.Count < 2 ? 0 : closed ? walk.Count : walk.Count - 1;
                return Enumerable.Range(0, steps).SelectMany(i => Between(walk[i], walk[(i + 1) % walk.Count], anyDirection));
            }

            /// <summary>The edges with both ends in the set.</summary>
            public IEnumerable<AttributedEdge> Among(IEnumerable<string> vertices)
            {
                var set = vertices.Select(Vertex).ToHashSet(StringComparer.Ordinal);
                return graph.Edges.Where(edge => set.Contains(edge.Source) && set.Contains(edge.Target));
            }

            /// <summary>The edges with exactly one end in the set.</summary>
            public IEnumerable<AttributedEdge> Crossing(IEnumerable<string> side)
            {
                var set = side.Select(Vertex).ToHashSet(StringComparer.Ordinal);
                return graph.Edges.Where(edge => set.Contains(edge.Source) != set.Contains(edge.Target));
            }

            public GraphOverlay<string, AttributedEdge> Partition(IEnumerable<IEnumerable<string>> groups)
            {
                IReadOnlyList<string>[] lists = [.. groups.Select(group => (IReadOnlyList<string>)[.. group])];
                return Overlay(GraphOverlayKind.Partition, lists.SelectMany(group => group), [], groups: lists);
            }

            public GraphOverlay<string, AttributedEdge> Overlay(
                GraphOverlayKind kind,
                IEnumerable<string> vertices,
                IEnumerable<AttributedEdge> edges,
                IEnumerable<IReadOnlyList<string>>? groups = null,
                IReadOnlyDictionary<string, string>? labels = null) =>
                new(name, kind, vertices.Select(Vertex).Distinct(StringComparer.Ordinal), edges.Distinct<AttributedEdge>(ReferenceEqualityComparer.Instance))
                {
                    Verification = Verdict is null ? null : Verification(Verdict),
                    Groups = groups is null ? [] : [.. groups.Select(group => (IReadOnlyList<string>)[.. group.Select(Vertex)])],
                    VertexLabels = labels is null ? new Dictionary<string, string>() : labels.ToDictionary(pair => Vertex(pair.Key), pair => pair.Value, StringComparer.Ordinal),
                };

            private GraphOverlayVerification<string, AttributedEdge> Verification(VerificationPayload verification)
            {
                if (!Enum.TryParse<CertificateClaim>(verification.Claim, ignoreCase: true, out var claim))
                {
                    throw CliException.Usage($"{origin} has the unknown claim '{verification.Claim}'.");
                }

                return new(
                    claim,
                    verification.Violations.Select(violation => new GraphOverlayViolation<string, AttributedEdge>(
                        violation.Message,
                        violation.Vertices.Select(Vertex),
                        violation.Edges.Select(Edge))));
            }

            private Dictionary<(string, string), List<AttributedEdge>> IndexPairs()
            {
                var pairs = new Dictionary<(string, string), List<AttributedEdge>>();
                foreach (var edge in graph.Edges)
                {
                    if (!pairs.TryGetValue((edge.Source, edge.Target), out var list))
                    {
                        pairs[(edge.Source, edge.Target)] = list = [];
                    }

                    list.Add(edge);
                }

                return pairs;
            }
        }
    }
}
