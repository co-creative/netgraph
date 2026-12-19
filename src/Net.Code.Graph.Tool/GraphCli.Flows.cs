using Net.Code.Graph.Algorithms.ShortestPaths;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        public int RunMaxFlow(Invocation invocation, string input, string source, string target, string capacityKey, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                if (string.Equals(source, target, StringComparison.Ordinal))
                {
                    throw CliException.Usage("--source and --target must name different vertices.");
                }

                var graph = LoadGraph(invocation, input);
                if (!graph.IsDirected)
                {
                    throw CliException.Algorithm(
                        "Maximum flow needs a directed graph; write each undirected edge as two directed edges, one in each direction.");
                }

                var directed = graph.DirectedGraph!;
                RequireVertex(directed.ContainsVertex(source), "Source", source, input);
                RequireVertex(directed.ContainsVertex(target), "Target", target, input);

                var references = EdgeReferenceMap.For(graph);
                Func<AttributedEdge, double> capacity = edge => ReadNonNegativeWeight(edge, capacityKey, "capacity");
                var flow = directed.EdmondsKarpMaxFlow(source, target, capacity, cancellationToken);
                EdgeFlowPayload[] flows = [.. flow.EdgeFlows.Select(edgeFlow => new EdgeFlowPayload(references[edgeFlow.Edge], edgeFlow.Flow))];
                var result = new MaxFlowPayload
                {
                    Source = source,
                    Target = target,
                    MaxFlow = flow.MaxFlow,
                    EdgeFlows = [.. flows.Where(edgeFlow => edgeFlow.Flow != 0d)],
                    MinCut = new MinCutPayload([.. flow.SourcePartition], [.. flow.SinkPartition], [.. flow.MinCutEdges.Select(edge => references[edge])]),
                    Certificate = invocation.Verify ? new MaxFlowCertificate(flows, [.. flow.SourcePartition]) : null,
                    Verification = invocation.Verify ? VerificationPayload.From(flow.Verify(directed, capacity), references) : null,
                };

                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                _console.WriteLine($"source: {result.Source}");
                _console.WriteLine($"target: {result.Target}");
                _console.WriteLine($"maxFlow: {Format(result.MaxFlow)}");
                _console.WriteLine($"sourceSide: {string.Join(", ", result.MinCut.SourceSide)}");
                _console.WriteLine($"sinkSide: {string.Join(", ", result.MinCut.SinkSide)}");
                _console.WriteLine($"cutEdges: {string.Join(", ", result.MinCut.Edges.Select(edge => $"{edge.Source} -> {edge.Target}"))}");
                foreach (var edgeFlow in result.EdgeFlows)
                {
                    _console.WriteLine($"flow: {edgeFlow.Edge.Source} -> {edgeFlow.Edge.Target} = {Format(edgeFlow.Flow)}");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunBipartiteMatching(Invocation invocation, string input, string? leftKey, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var references = EdgeReferenceMap.For(graph);
                var undirected = AsUndirectedGraph(graph, references);
                var left = leftKey is null ? BipartiteSides(undirected, input) : MarkedSides(graph, leftKey);
                foreach (var edge in undirected.Edges)
                {
                    if (left.Contains(edge.Source) == left.Contains(edge.Target))
                    {
                        throw CliException.Algorithm(
                            $"Edge '{edge.Source}' -- '{edge.Target}' joins two vertices of the {(left.Contains(edge.Source) ? "left" : "right")} side, so the graph is not bipartite with these sides.");
                    }
                }

                var matching = undirected.HopcroftKarpMaximumBipartiteMatching(left.Contains, cancellationToken);
                var edges = matching.Edges.Select(edge => references[edge]).ToArray();
                var result = new BipartiteMatchingPayload
                {
                    InputDirected = graph.IsDirected,
                    Left = [.. graph.Vertices.Where(left.Contains)],
                    Right = [.. graph.Vertices.Where(vertex => !left.Contains(vertex))],
                    Size = matching.Size,
                    Edges = edges,
                    VertexCover = [.. matching.VertexCover!],
                    Certificate = invocation.Verify ? new MatchingCertificate(edges, [.. matching.VertexCover!]) : null,
                    Verification = invocation.Verify ? VerificationPayload.From(matching.Verify(undirected), references) : null,
                };

                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"left: {string.Join(", ", result.Left)}");
                _console.WriteLine($"right: {string.Join(", ", result.Right)}");
                _console.WriteLine($"matchingSize: {result.Size}");
                foreach (var edge in result.Edges)
                {
                    _console.WriteLine($"match: {edge.Source} -- {edge.Target}");
                }

                _console.WriteLine($"vertexCover: {string.Join(", ", result.VertexCover)}");
                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        public int RunAllPairs(Invocation invocation, string input, string algorithm, string weightKey, int maxVertices, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var name = algorithm.ToLowerInvariant();
                if (name is not ("floyd-warshall" or "johnson"))
                {
                    throw CliException.Usage("Algorithm must be one of: floyd-warshall, johnson.");
                }

                if (maxVertices <= 0)
                {
                    throw CliException.Usage("--max-vertices must be a positive number.");
                }

                var graph = LoadGraph(invocation, input);
                if (graph.VertexCount > maxVertices)
                {
                    throw CliException.Usage(
                        $"The graph has {graph.VertexCount} vertices, more than '--max-vertices' allows ({maxVertices}); the output would hold {(long)graph.VertexCount * graph.VertexCount} distances.",
                        CliHints.AllPairsSize(input));
                }

                var references = EdgeReferenceMap.For(graph);
                var directed = AsDirectedGraph(graph, references);
                Func<AttributedEdge, double> weight = edge => ReadWeight(edge, weightKey);
                AllPairsShortestPathResult<string, AttributedEdge, double> table;
                try
                {
                    table = name == "johnson" ? directed.Johnson(weight, cancellationToken) : directed.FloydWarshall(weight, cancellationToken);
                }
                catch (InvalidOperationException exception)
                {
                    throw CliException.Algorithm(exception.Message, CliHints.NegativeCycle(input));
                }

                var vertices = table.Vertices;
                var result = new AllPairsPayload
                {
                    Algorithm = name,
                    InputDirected = graph.IsDirected,
                    Vertices = [.. vertices],
                    Distances = table.HasNegativeCycle
                        ? []
                        : [.. vertices.Select(from => (IReadOnlyList<double?>)[.. vertices.Select(to => table.DistanceBetween(from, to))])],
                    NegativeCycle = [.. table.NegativeCycle.Select(edge => references[edge])],
                    Certificate = invocation.Verify ? AllPairsCertificate(table, references) : null,
                    Verification = invocation.Verify ? VerificationPayload.From(table.Verify(directed, weight), references) : null,
                };

                if (Publish(invocation, result))
                {
                    return ExitCodes.Success;
                }

                _console.WriteLine($"algorithm: {result.Algorithm}");
                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"vertices: {result.Vertices.Count}");
                if (result.NegativeCycle.Count > 0)
                {
                    _console.WriteLine($"negativeCycle: {string.Join(" -> ", table.NegativeCycle.Select(edge => edge.Source).Append(table.NegativeCycle[0].Source))}");
                }

                for (var row = 0; row < result.Distances.Count; row++)
                {
                    var reached = result.Vertices
                        .Select((vertex, column) => (vertex, distance: result.Distances[row][column]))
                        .Where(cell => cell.distance is not null)
                        .Select(cell => $"{cell.vertex}={Format(cell.distance!.Value)}");
                    _console.WriteLine($"from {result.Vertices[row]}: {string.Join(", ", reached)}");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        /// <summary>
        /// The left side of the bipartite test: the side with the first vertex of each component. A graph that has no
        /// two sides is an algorithm error whose hint names its odd cycle.
        /// </summary>
        private static HashSet<string> BipartiteSides(UndirectedGraph<string, AttributedEdge> graph, string input)
        {
            var bipartition = graph.Bipartition();
            if (!bipartition.IsBipartite)
            {
                var cycle = string.Join(" -> ", bipartition.OddCycle.Append(bipartition.OddCycle[0]));
                throw CliException.Algorithm(
                    "The graph is not bipartite, so its vertices have no two sides to match between.",
                    CliHints.OddCycle(input, cycle));
            }

            return new HashSet<string>(bipartition.Left, StringComparer.Ordinal);
        }

        /// <summary>The vertices whose <paramref name="leftKey"/> attribute is <c>true</c> or <c>1</c>; <c>false</c>, <c>0</c> or no value puts a vertex on the right.</summary>
        private static HashSet<string> MarkedSides(GraphDocument graph, string leftKey)
        {
            var left = new HashSet<string>(StringComparer.Ordinal);
            foreach (var vertex in graph.Vertices)
            {
                if (!graph.VertexAttributes.TryGetValue(vertex, out var attributes) || !attributes.TryGetValue(leftKey, out var value))
                {
                    continue;
                }

                if (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1")
                {
                    left.Add(vertex);
                }
                else if (!value.Equals("false", StringComparison.OrdinalIgnoreCase) && value != "0")
                {
                    throw CliException.Algorithm($"Vertex '{vertex}' has '{value}' for '{leftKey}'; use true, 1, false or 0.");
                }
            }

            return left;
        }

        /// <summary>
        /// The certificate of an all-pairs run: the first edge of every shortest path as a position in the list of
        /// those edges, or the negative cycle alone.
        /// </summary>
        private static AllPairsCertificate AllPairsCertificate(
            AllPairsShortestPathResult<string, AttributedEdge, double> table,
            IReadOnlyDictionary<AttributedEdge, EdgeReference> references)
        {
            if (table.HasNegativeCycle)
            {
                return new AllPairsCertificate([], [], [.. table.NegativeCycle.Select(edge => references[edge])]);
            }

            var vertices = table.Vertices;
            var first = new EdgeReference?[vertices.Count, vertices.Count];
            var used = new SortedDictionary<int, EdgeReference>();
            for (var row = 0; row < vertices.Count; row++)
            {
                for (var column = 0; column < vertices.Count; column++)
                {
                    if (row != column && table.TryGetPath(vertices[row], vertices[column], out var path))
                    {
                        var reference = references[path.Edges[0]];
                        first[row, column] = reference;
                        used.TryAdd(reference.Index, reference);
                    }
                }
            }

            var position = used.Keys.Select((index, at) => (index, at)).ToDictionary(pair => pair.index, pair => pair.at);
            return new AllPairsCertificate(
                [.. used.Values],
                [
                    .. Enumerable.Range(0, vertices.Count).Select(row => (IReadOnlyList<int?>)
                    [
                        .. Enumerable.Range(0, vertices.Count).Select(column => first[row, column] is { } reference ? position[reference.Index] : (int?)null),
                    ]),
                ],
                []);
        }
    }
}
