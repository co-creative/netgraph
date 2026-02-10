namespace Net.Code.Graph.Abstractions;

/// <summary>
/// Represents a directed edge between two vertices.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public interface IEdge<TVertex>
{
    /// <summary>
    /// Gets the source vertex of the edge.
    /// </summary>
    TVertex Source { get; }

    /// <summary>
    /// Gets the target vertex of the edge.
    /// </summary>
    TVertex Target { get; }
}
