using System.Globalization;
using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Structures;

/// <summary>
/// Default edge: a source and a target vertex, used by both directed and undirected graphs.
/// </summary>
/// <remarks>
/// A tuple converts to an edge implicitly, so graphs can be written as <c>Graph.CreateDirected&lt;int&gt;([(1, 2), (2, 3)])</c>.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <param name="Source">The source vertex.</param>
/// <param name="Target">The target vertex.</param>
public readonly record struct Edge<TVertex>(TVertex Source, TVertex Target) : IEdge<TVertex>
{
    /// <summary>Converts a (source, target) tuple to an edge.</summary>
    /// <param name="edge">The tuple.</param>
    public static implicit operator Edge<TVertex>((TVertex Source, TVertex Target) edge) => new(edge.Source, edge.Target);

    /// <summary>Returns <c>(Source, Target)</c>, the same shape as the tuple that converts to this edge.</summary>
    /// <returns>The edge as culture-invariant text.</returns>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"({Source}, {Target})");
}
