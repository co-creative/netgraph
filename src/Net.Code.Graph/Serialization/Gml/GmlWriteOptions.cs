namespace Net.Code.Graph.Serialization.Gml;

/// <summary>
/// Options for writing Graph Modelling Language (GML).
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class GmlWriteOptions<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    /// <summary>Gets the attributes of the graph itself, written before the nodes.</summary>
    public IReadOnlyDictionary<string, string>? GraphAttributes { get; init; }

    /// <summary>Gets a function that returns the attributes of a vertex, such as <c>label</c>.</summary>
    public Func<TVertex, IReadOnlyDictionary<string, string>>? VertexAttributesSelector { get; init; }

    /// <summary>Gets a function that returns the attributes of an edge, such as <c>weight</c>.</summary>
    public Func<TEdge, IReadOnlyDictionary<string, string>>? EdgeAttributesSelector { get; init; }
}
