namespace Net.Code.Graph.Algorithms.Condensation;

/// <summary>
/// An edge that stands for a path of the original graph between two kept vertices.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type of the original graph.</typeparam>
public sealed class MergedEdge<TVertex, TEdge> : IEdge<TVertex>
{
    internal MergedEdge(TVertex source, TVertex target, TEdge[] edges)
    {
        Source = source;
        Target = target;
        Edges = ReadOnlyResults.List(edges);
    }

    /// <summary>
    /// Gets the kept vertex where the path starts.
    /// </summary>
    public TVertex Source { get; }

    /// <summary>
    /// Gets the kept vertex where the path ends.
    /// </summary>
    public TVertex Target { get; }

    /// <summary>
    /// Gets the edges of the path in order; a single edge when the original graph joins the two vertices directly.
    /// </summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>
    /// Returns the two ends and the length of the path, such as <c>a -&gt; d (3 edges)</c>.
    /// </summary>
    /// <returns>A short description of the edge.</returns>
    public override string ToString() => $"{Source} -> {Target} ({Edges.Count} {(Edges.Count == 1 ? "edge" : "edges")})";
}
