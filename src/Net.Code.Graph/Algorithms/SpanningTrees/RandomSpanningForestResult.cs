namespace Net.Code.Graph.Algorithms.SpanningTrees;

/// <summary>
/// A spanning forest drawn at random: one tree per connected component.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class RandomSpanningForestResult<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    internal RandomSpanningForestResult(TEdge[] edges, int vertexCount)
    {
        Edges = ReadOnlyResults.List(edges);
        VertexCount = vertexCount;
    }

    /// <summary>Gets the chosen edges, in the order in which the trees grew.</summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>Gets the number of vertices in the graph.</summary>
    public int VertexCount { get; }

    /// <summary>Gets the number of trees, isolated vertices included.</summary>
    public int ComponentCount => VertexCount - Edges.Count;

    /// <summary>Gets a value indicating whether the forest is a single spanning tree.</summary>
    public bool IsSpanningTree => ComponentCount <= 1;
}
