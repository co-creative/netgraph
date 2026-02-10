using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Msagl;

/// <summary>
/// Options for exporting graphs through the MSAGL bridge.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class MsaglExportOptions<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    /// <summary>
    /// Gets or sets a selector for node labels.
    /// </summary>
    public Func<TVertex, string?>? VertexLabelSelector { get; init; }

    /// <summary>
    /// Gets or sets a selector for edge labels.
    /// </summary>
    public Func<TEdge, string?>? EdgeLabelSelector { get; init; }
}
