using System.Collections.Immutable;

namespace Net.Code.Graph.Tool.Json;

/// <summary>The payload of <c>graph run max-flow</c>.</summary>
internal sealed record MaxFlowPayload : VerifiablePayload<MaxFlowCertificate>
{
    public required string Source { get; init; }

    public required string Target { get; init; }

    /// <summary>The value of a maximum flow from the source to the target.</summary>
    public required double MaxFlow { get; init; }

    /// <summary>The edges that carry flow, in file order; edges without flow are left out.</summary>
    public required IReadOnlyList<EdgeFlowPayload> EdgeFlows { get; init; }

    /// <summary>A minimum cut, whose capacity equals <see cref="MaxFlow"/>.</summary>
    public required MinCutPayload MinCut { get; init; }
}

/// <summary>The flow on one edge.</summary>
/// <param name="Edge">The edge.</param>
/// <param name="Flow">The flow it carries, at most its capacity.</param>
internal sealed record EdgeFlowPayload(EdgeReference Edge, double Flow);

/// <summary>A minimum cut: the two sides and the edges from the source side to the sink side.</summary>
/// <param name="SourceSide">The vertices the source still reaches through edges with capacity left, in the order the search reached them.</param>
/// <param name="SinkSide">The other vertices, in file order.</param>
/// <param name="Edges">The edges from the source side to the sink side, in file order.</param>
internal sealed record MinCutPayload(IReadOnlyList<string> SourceSide, IReadOnlyList<string> SinkSide, IReadOnlyList<EdgeReference> Edges);

/// <summary>The certificate of <c>run max-flow</c>: the flow on every edge, and the source side of the cut it saturates.</summary>
/// <param name="Flows">The flow on every edge of the file, zero included, in file order.</param>
/// <param name="SourceSide">The source side of the minimum cut.</param>
internal sealed record MaxFlowCertificate(IReadOnlyList<EdgeFlowPayload> Flows, IReadOnlyList<string> SourceSide);

/// <summary>The payload of <c>graph run spanning-tree</c>.</summary>
internal sealed record SpanningTreePayload : VerifiablePayload<SpanningTreeCertificate>
{
    /// <summary>The algorithm: <c>kruskal</c> or <c>prim</c>.</summary>
    public required string Algorithm { get; init; }

    public required bool InputDirected { get; init; }

    /// <summary>The edges of a minimum spanning forest, in the order the algorithm chose them.</summary>
    public required IReadOnlyList<EdgeReference> Edges { get; init; }

    public required double TotalWeight { get; init; }

    /// <summary>The number of connected components: one tree per component.</summary>
    public required int ComponentCount { get; init; }

    /// <summary>Whether the forest is a single tree that reaches every vertex.</summary>
    public required bool IsSpanningTree { get; init; }
}

/// <summary>The certificate of <c>run spanning-tree</c>: the forest edges, which the checker tests with the cycle property.</summary>
/// <param name="Forest">The edges of the forest.</param>
internal sealed record SpanningTreeCertificate(IReadOnlyList<EdgeReference> Forest);

/// <summary>The payload of <c>graph run bipartite-matching</c>.</summary>
internal sealed record BipartiteMatchingPayload : VerifiablePayload<MatchingCertificate>
{
    public required bool InputDirected { get; init; }

    /// <summary>The left side, in file order: from <c>--left-key</c>, or the side of the bipartite test that holds each component's first vertex.</summary>
    public required IReadOnlyList<string> Left { get; init; }

    /// <summary>The right side, in file order.</summary>
    public required IReadOnlyList<string> Right { get; init; }

    /// <summary>The number of matched edges.</summary>
    public required int Size { get; init; }

    /// <summary>The matched edges, in the file order of their left vertex.</summary>
    public required IReadOnlyList<EdgeReference> Edges { get; init; }

    /// <summary>A vertex cover with <see cref="Size"/> vertices (König), which proves that no matching is larger.</summary>
    public required IReadOnlyList<string> VertexCover { get; init; }
}

/// <summary>The payload of <c>graph run all-pairs</c>.</summary>
internal sealed record AllPairsPayload : VerifiablePayload<AllPairsCertificate>
{
    /// <summary>The algorithm: <c>floyd-warshall</c> or <c>johnson</c>.</summary>
    public required string Algorithm { get; init; }

    public required bool InputDirected { get; init; }

    /// <summary>The vertices in file order; rows and columns of <see cref="Distances"/> follow it.</summary>
    public required IReadOnlyList<string> Vertices { get; init; }

    /// <summary>
    /// The distance from the vertex of each row to the vertex of each column, <see langword="null"/> when there is no
    /// path; empty when there is a negative cycle.
    /// </summary>
    public required IReadOnlyList<IReadOnlyList<double?>> Distances { get; init; }

    /// <summary>The edges of one negative cycle, in order; empty when there is none.</summary>
    public required IReadOnlyList<EdgeReference> NegativeCycle { get; init; }
}

/// <summary>
/// The certificate of <c>run all-pairs</c>: the first edge of a shortest path for every pair, as a matrix of positions
/// in one list of edges, or a negative cycle.
/// </summary>
/// <param name="Edges">
/// Each edge that is the first edge of some shortest path, once, in file order; empty when there is a negative cycle.
/// </param>
/// <param name="FirstEdge">
/// A row per vertex and a column per vertex, in the order of <c>vertices</c>: the position in <paramref name="Edges"/>
/// of the first edge of a shortest path from the row vertex to the column vertex, <see langword="null"/> on the
/// diagonal and when there is no path; empty when there is a negative cycle.
/// </param>
/// <param name="NegativeCycle">The edges of one negative cycle, in order; empty when there is none.</param>
internal sealed record AllPairsCertificate(
    IReadOnlyList<EdgeReference> Edges,
    IReadOnlyList<IReadOnlyList<int?>> FirstEdge,
    IReadOnlyList<EdgeReference> NegativeCycle);

/// <summary>The payload of <c>graph run assignment</c>.</summary>
internal sealed record AssignmentPayload : VerifiablePayload<AssignmentCertificate>
{
    /// <summary>Whether the assignment maximizes the total (<c>--maximize</c>) instead of minimizing it.</summary>
    public required bool Maximize { get; init; }

    /// <summary>The row names, in file order.</summary>
    public required IReadOnlyList<string> Rows { get; init; }

    /// <summary>The column names, in file order.</summary>
    public required IReadOnlyList<string> Columns { get; init; }

    /// <summary>The assigned pairs, in row order; with more rows than columns, some rows are left out.</summary>
    public required IReadOnlyList<AssignmentPairPayload> Pairs { get; init; }

    /// <summary>The sum of the assigned cells, in the values of the file.</summary>
    public required double TotalCost { get; init; }

    /// <summary>
    /// The dual price of each row. With the column prices they add up to at most each cell (at least, with
    /// <c>--maximize</c>), and to exactly the cell on every assigned pair.
    /// </summary>
    public required ImmutableSortedDictionary<string, double> RowPotentials { get; init; }

    /// <summary>The dual price of each column; see <see cref="RowPotentials"/>.</summary>
    public required ImmutableSortedDictionary<string, double> ColumnPotentials { get; init; }
}

/// <summary>A row assigned to a column.</summary>
/// <param name="Row">The row name.</param>
/// <param name="Column">The column name.</param>
/// <param name="Cost">The value of the cell.</param>
internal sealed record AssignmentPairPayload(string Row, string Column, double Cost);

/// <summary>The certificate of <c>run assignment</c>: the row and column potentials that prove the total optimal.</summary>
/// <param name="RowPotentials">The potential of each row.</param>
/// <param name="ColumnPotentials">The potential of each column.</param>
internal sealed record AssignmentCertificate(
    ImmutableSortedDictionary<string, double> RowPotentials,
    ImmutableSortedDictionary<string, double> ColumnPotentials);
