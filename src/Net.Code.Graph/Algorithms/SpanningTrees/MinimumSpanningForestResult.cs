using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.SpanningTrees;

/// <summary>
/// Represents the result of a minimum spanning forest computation.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class MinimumSpanningForestResult<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    internal MinimumSpanningForestResult(
        IReadOnlyList<TEdge> edges,
        double totalWeight,
        int componentCount,
        int vertexCount)
    {
        ArgumentNullException.ThrowIfNull(edges);

        Edges = edges;
        TotalWeight = totalWeight;
        ComponentCount = componentCount;
        VertexCount = vertexCount;
    }

    /// <summary>
    /// Gets selected edges in the minimum spanning forest.
    /// </summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>
    /// Gets the total weight of selected edges.
    /// </summary>
    public double TotalWeight { get; }

    /// <summary>
    /// Gets the number of connected components in the input graph.
    /// </summary>
    public int ComponentCount { get; }

    /// <summary>
    /// Gets the number of vertices in the input graph.
    /// </summary>
    public int VertexCount { get; }

    /// <summary>
    /// Gets a value indicating whether the input graph was connected.
    /// </summary>
    public bool IsSpanningTree => ComponentCount <= 1;
}
