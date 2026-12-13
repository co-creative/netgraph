using System.Globalization;

namespace Net.Code.Graph;

/// <summary>
/// An edge seen in the opposite direction: <see cref="Source"/> is the target of <see cref="Original"/> and
/// <see cref="Target"/> its source. Returned by <see cref="GraphViewExtensions.Reversed{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge})"/>.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The type of the original edge.</typeparam>
/// <param name="Original">The edge of the underlying graph.</param>
public readonly record struct ReversedEdge<TVertex, TEdge>(TEdge Original) : IEdge<TVertex>
    where TEdge : IEdge<TVertex>
{
    /// <summary>Gets the vertex the reversed edge leaves: the target of <see cref="Original"/>.</summary>
    public TVertex Source => Original.Target;

    /// <summary>Gets the vertex the reversed edge enters: the source of <see cref="Original"/>.</summary>
    public TVertex Target => Original.Source;

    /// <summary>Returns <c>(Source, Target)</c> of the reversed edge.</summary>
    /// <returns>The edge as culture-invariant text.</returns>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"({Source}, {Target})");
}
