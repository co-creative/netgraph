using Net.Code.Graph.Algorithms.Flow;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>Checks a maximum flow against its minimum cut (max-flow min-cut duality) in O(V + E).</summary>
internal static class FlowChecker
{
    /// <summary>
    /// Checks capacity bounds and conservation, the flow value, the partition, saturation of the cut, and that the flow
    /// value equals the cut capacity. Claim <see cref="CertificateClaim.Optimal"/>.
    /// </summary>
    public static VerificationResult<TVertex, TEdge> Check<TVertex, TEdge>(
        MaxFlowResult<TVertex, TEdge> result, CheckGraph<TVertex, TEdge> graph, Func<TEdge, double> capacity, double tolerance)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(capacity);
        CostTolerance.Validate(tolerance, nameof(tolerance));
        var compare = new CostTolerance<double>(tolerance);
        var violations = new Violations<TVertex, TEdge>();
        var source = graph.RequireId(result.Source);
        var sink = graph.RequireId(result.Sink);

        if (result.EdgeFlows.Count != graph.EdgeCount)
        {
            violations.Add(
                CertificateViolationKind.MissingEdge,
                $"The result has flows for {result.EdgeFlows.Count} edges, but the graph has {graph.EdgeCount} edges.",
                [],
                []);
            return violations.ToResult(CertificateClaim.Optimal);
        }

        var edgeComparer = EqualityComparer<TEdge>.Default;
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            if (!edgeComparer.Equals(result.EdgeFlows[e].Edge, graph.Edges[e]))
            {
                violations.Add(CertificateViolationKind.MissingEdge, $"Flow {e} is for an edge that is not the graph's edge {e}.", [], [result.EdgeFlows[e].Edge]);
            }
        }

        if (!violations.IsEmpty)
        {
            return violations.ToResult(CertificateClaim.Optimal);
        }

        var capacities = new double[graph.EdgeCount];
        var inflow = new double[graph.VertexCount];
        var outflow = new double[graph.VertexCount];
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (s, t) = (graph.Sources[e], graph.Targets[e]);
            var flow = result.EdgeFlows[e].Flow;
            capacities[e] = capacity(graph.Edges[e]);
            if (!double.IsFinite(flow) || !compare.LessOrEqual(0, flow) || !compare.LessOrEqual(flow, capacities[e]))
            {
                violations.Add(
                    CertificateViolationKind.Capacity,
                    $"The edge {graph.Vertices[s]} -> {graph.Vertices[t]} carries {flow}, outside 0 to its capacity {capacities[e]}.",
                    [graph.Vertices[s], graph.Vertices[t]],
                    [graph.Edges[e]]);
            }

            outflow[s] += flow;
            inflow[t] += flow;
        }

        for (var v = 0; v < graph.VertexCount; v++)
        {
            if (v != source && v != sink && !compare.AreEqual(inflow[v], outflow[v]))
            {
                violations.Add(
                    CertificateViolationKind.Conservation,
                    $"'{graph.Vertices[v]}' receives {inflow[v]} but sends {outflow[v]}.",
                    [graph.Vertices[v]],
                    []);
            }
        }

        var value = outflow[source] - inflow[source];
        if (!compare.AreEqual(result.MaxFlow, value))
        {
            violations.Add(
                CertificateViolationKind.Value,
                $"The flow value is {result.MaxFlow}, but the net flow out of the source is {value}.",
                [result.Source],
                []);
        }

        var onSourceSide = CheckPartition(result, graph, source, sink, violations);
        if (onSourceSide is null)
        {
            return violations.ToResult(CertificateClaim.Optimal);
        }

        CheckCut(result, graph, capacities, onSourceSide, compare, violations);
        return violations.ToResult(CertificateClaim.Optimal);
    }

    /// <summary>Checks that the two sides partition the vertices with the source and sink apart; returns the side of each vertex.</summary>
    private static bool[]? CheckPartition<TVertex, TEdge>(
        MaxFlowResult<TVertex, TEdge> result, CheckGraph<TVertex, TEdge> graph, int source, int sink, Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var side = new sbyte[graph.VertexCount];
        var partitionOk = true;
        Assign(result.SourcePartition, 1);
        Assign(result.SinkPartition, -1);
        for (var v = 0; v < graph.VertexCount; v++)
        {
            if (side[v] == 0)
            {
                partitionOk = false;
                violations.Add(CertificateViolationKind.Partition, $"'{graph.Vertices[v]}' is on neither side of the cut.", [graph.Vertices[v]], []);
            }
        }

        if (side[source] != 1 || side[sink] != -1)
        {
            partitionOk = false;
            violations.Add(CertificateViolationKind.Partition, "The source and the sink are not on their own sides of the cut.", [result.Source, result.Sink], []);
        }

        return partitionOk ? Array.ConvertAll(side, value => value > 0) : null;

        void Assign(IReadOnlyCollection<TVertex> vertices, sbyte value)
        {
            foreach (var vertex in vertices)
            {
                var id = graph.RequireId(vertex);
                if (side[id] != 0)
                {
                    partitionOk = false;
                    violations.Add(CertificateViolationKind.Partition, $"'{vertex}' is listed on a side of the cut twice.", [vertex], []);
                }

                side[id] = value;
            }
        }
    }

    private static void CheckCut<TVertex, TEdge>(
        MaxFlowResult<TVertex, TEdge> result,
        CheckGraph<TVertex, TEdge> graph,
        double[] capacities,
        bool[] onSourceSide,
        CostTolerance<double> compare,
        Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var cutCapacity = 0d;
        var crossing = 0;
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (s, t) = (graph.Sources[e], graph.Targets[e]);
            var flow = result.EdgeFlows[e].Flow;
            if (onSourceSide[s] && !onSourceSide[t])
            {
                crossing++;
                cutCapacity += capacities[e];
                if (!compare.AreEqual(flow, capacities[e]))
                {
                    violations.Add(
                        CertificateViolationKind.CutNotSaturated,
                        $"The cut edge {graph.Vertices[s]} -> {graph.Vertices[t]} carries {flow} of its capacity {capacities[e]}.",
                        [graph.Vertices[s], graph.Vertices[t]],
                        [graph.Edges[e]]);
                }
            }
            else if (!onSourceSide[s] && onSourceSide[t] && !compare.AreEqual(flow, 0))
            {
                violations.Add(
                    CertificateViolationKind.CutNotSaturated,
                    $"The edge {graph.Vertices[s]} -> {graph.Vertices[t]} carries {flow} back across the cut.",
                    [graph.Vertices[s], graph.Vertices[t]],
                    [graph.Edges[e]]);
            }
        }

        var listedCrossing = 0;
        foreach (var edge in result.MinCutEdges)
        {
            var (s, t) = (graph.RequireId(edge.Source), graph.RequireId(edge.Target));
            if (onSourceSide[s] && !onSourceSide[t])
            {
                listedCrossing++;
            }
            else
            {
                violations.Add(CertificateViolationKind.Partition, $"The listed cut edge {edge.Source} -> {edge.Target} does not cross the cut.", [edge.Source, edge.Target], [edge]);
            }
        }

        if (listedCrossing != crossing)
        {
            violations.Add(CertificateViolationKind.Value, $"The cut has {crossing} edges, but the result lists {listedCrossing}.", [], []);
        }

        if (!compare.AreEqual(result.MaxFlow, cutCapacity))
        {
            violations.Add(
                CertificateViolationKind.Value,
                $"The flow value {result.MaxFlow} differs from the cut capacity {cutCapacity}.",
                [result.Source, result.Sink],
                [.. result.MinCutEdges]);
        }
    }
}
