namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>
/// The kind of rule a certificate breaks.
/// </summary>
public enum CertificateViolationKind
{
    /// <summary>The answer has no short certificate, so it cannot be verified.</summary>
    NoCertificate,

    /// <summary>The certificate names an edge that the graph does not contain.</summary>
    MissingEdge,

    /// <summary>The distance of the source vertex is not zero.</summary>
    SourceDistance,

    /// <summary>A reached vertex has no parent edge, or its parent edge does not come from a reached vertex.</summary>
    MissingParent,

    /// <summary>Following parent edges from a vertex does not lead back to the source.</summary>
    DetachedParent,

    /// <summary>A parent edge is not tight: the vertex's distance differs from its parent's distance plus the weight.</summary>
    ParentNotTight,

    /// <summary>An edge offers a shorter distance than the one reported: d(target) &gt; d(source) + weight.</summary>
    EdgeConstraint,

    /// <summary>An edge has a negative weight where the certificate needs non-negative weights.</summary>
    NegativeWeight,

    /// <summary>
    /// A search that stopped early left an edge to an unsettled vertex that could lead to a shorter path than a
    /// settled distance.
    /// </summary>
    Frontier,

    /// <summary>The edges or vertices given as a cycle do not form a closed walk in the graph.</summary>
    NotACycle,

    /// <summary>A cycle given as evidence does not have the required weight or length (negative, or odd).</summary>
    CycleProperty,

    /// <summary>An order or partition misses a vertex, lists one twice, or lists one that is not in the graph.</summary>
    Partition,

    /// <summary>An edge goes backward in a topological order.</summary>
    BackwardEdge,

    /// <summary>A component is not connected (or, for strong components, not strongly connected).</summary>
    NotConnected,

    /// <summary>
    /// Components are not maximal: an edge joins two components, or the components of a strong decomposition reach
    /// each other in a cycle.
    /// </summary>
    NotMaximal,

    /// <summary>A flow is negative or exceeds the edge's capacity.</summary>
    Capacity,

    /// <summary>Flow into a vertex other than the source and sink differs from the flow out of it.</summary>
    Conservation,

    /// <summary>
    /// The cut is not tight: an edge from the source side to the sink side is not saturated, or an edge back from the
    /// sink side carries flow.
    /// </summary>
    CutNotSaturated,

    /// <summary>A reported value (flow value, cut capacity, total weight or total cost) does not match its evidence.</summary>
    Value,

    /// <summary>The edges given as a forest contain a cycle, or do not span a component of the graph.</summary>
    NotAForest,

    /// <summary>A non-forest edge is lighter than a forest edge on the path between its endpoints.</summary>
    CycleRule,

    /// <summary>Two matched edges share a vertex, or an assignment uses a row or a column twice.</summary>
    SharedVertex,

    /// <summary>A vertex cover misses an edge, or its size differs from the matching's.</summary>
    Cover,

    /// <summary>Two adjacent vertices have the same color, or a vertex has no color.</summary>
    Coloring,

    /// <summary>A vertex mapping is not a bijection, or it does not carry edges onto edges.</summary>
    Mapping,

    /// <summary>The dual potentials of an assignment break a constraint: they exceed a cost, are not tight on an assigned cell, or have the wrong sign.</summary>
    Potential,

    /// <summary>An edge joins two vertices on the same side of a bipartition.</summary>
    SameSide,

    /// <summary>A sum or difference in the check overflowed the cost type.</summary>
    Overflow,
}
