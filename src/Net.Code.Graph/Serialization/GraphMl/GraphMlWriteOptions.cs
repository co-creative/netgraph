using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Serialization.GraphMl;

/// <summary>
/// Options for GraphML writer data-key and data-element output.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class GraphMlWriteOptions<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    /// <summary>
    /// Gets or sets GraphML key declarations emitted under the <c>graphml</c> root.
    /// </summary>
    public IReadOnlyList<GraphMlDataKey> DataKeys { get; init; } = [];

    /// <summary>
    /// Gets or sets graph-level data values keyed by GraphML key id.
    /// </summary>
    public IReadOnlyDictionary<string, string>? GraphData { get; init; }

    /// <summary>
    /// Gets or sets a selector for node-level data keyed by GraphML key id.
    /// </summary>
    public Func<TVertex, IReadOnlyDictionary<string, string>>? VertexDataSelector { get; init; }

    /// <summary>
    /// Gets or sets a selector for edge-level data keyed by GraphML key id.
    /// </summary>
    public Func<TEdge, IReadOnlyDictionary<string, string>>? EdgeDataSelector { get; init; }
}
