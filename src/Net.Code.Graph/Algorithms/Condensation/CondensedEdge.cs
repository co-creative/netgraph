namespace Net.Code.Graph.Algorithms.Condensation;

/// <summary>
/// An edge of a condensed graph: it joins two components and carries the edges of the original graph that run from
/// the first component to the second.
/// </summary>
/// <typeparam name="TEdge">The edge type of the original graph.</typeparam>
public sealed class CondensedEdge<TEdge> : IEdge<int>
{
    internal CondensedEdge(int source, int target, TEdge[] edges)
    {
        Source = source;
        Target = target;
        Edges = ReadOnlyResults.List(edges);
    }

    /// <summary>
    /// Gets the index of the component the edge leaves.
    /// </summary>
    public int Source { get; }

    /// <summary>
    /// Gets the index of the component the edge enters.
    /// </summary>
    public int Target { get; }

    /// <summary>
    /// Gets the edges of the original graph from a vertex of the source component to a vertex of the target component,
    /// in insertion order.
    /// </summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>
    /// Returns the component indexes and the number of original edges, such as <c>0 -&gt; 1 (2 edges)</c>.
    /// </summary>
    /// <returns>A short description of the edge.</returns>
    public override string ToString() => $"{Source} -> {Target} ({Edges.Count} {(Edges.Count == 1 ? "edge" : "edges")})";
}
