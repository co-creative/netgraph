using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Graphviz;

/// <summary>
/// Options for Graphviz DOT output.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class DotWriteOptions<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    /// <summary>
    /// Gets or sets the DOT graph name. Defaults to <c>G</c>.
    /// </summary>
    public string GraphName { get; init; } = "G";

    /// <summary>
    /// Gets or sets graph-level attributes.
    /// </summary>
    public IReadOnlyDictionary<string, string>? GraphAttributes { get; init; }

    /// <summary>
    /// Gets or sets a selector for vertex labels.
    /// </summary>
    public Func<TVertex, string?>? VertexLabelSelector { get; init; }

    /// <summary>
    /// Gets or sets a selector for edge labels.
    /// </summary>
    public Func<TEdge, string?>? EdgeLabelSelector { get; init; }

    /// <summary>
    /// Gets or sets a selector for vertex attributes.
    /// </summary>
    public Func<TVertex, IReadOnlyDictionary<string, string>>? VertexAttributesSelector { get; init; }

    /// <summary>
    /// Gets or sets a selector for edge attributes.
    /// </summary>
    public Func<TEdge, IReadOnlyDictionary<string, string>>? EdgeAttributesSelector { get; init; }
}
