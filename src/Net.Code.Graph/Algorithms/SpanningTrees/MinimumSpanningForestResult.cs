using System.Numerics;
using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.SpanningTrees;

/// <summary>
/// The result of a minimum spanning forest computation: one minimum spanning tree per connected component.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
/// <typeparam name="TCost">The edge weight type.</typeparam>
public sealed class MinimumSpanningForestResult<TVertex, TEdge, TCost>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
    where TCost : struct, INumber<TCost>
{
    internal MinimumSpanningForestResult(IReadOnlyList<TEdge> edges, TCost totalWeight, int componentCount, int vertexCount)
    {
        Edges = ReadOnlyResults.List(edges);
        TotalWeight = totalWeight;
        ComponentCount = componentCount;
        VertexCount = vertexCount;
    }

    /// <summary>Gets the chosen edges, in the order the algorithm selected them.</summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>Gets the sum of the weights of <see cref="Edges"/>.</summary>
    public TCost TotalWeight { get; }

    /// <summary>Gets the number of connected components in the graph, isolated vertices included.</summary>
    public int ComponentCount { get; }

    /// <summary>Gets the number of vertices in the graph.</summary>
    public int VertexCount { get; }

    /// <summary>Gets a value indicating whether the graph is connected, so the forest is a single spanning tree.</summary>
    public bool IsSpanningTree => ComponentCount <= 1;
}
