namespace Net.Code.Graph.Msagl;

/// <summary>
/// The route of one edge, from the boundary of its source box to the boundary of its target box.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class EdgeLayout<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    internal EdgeLayout(TEdge edge, IReadOnlyList<BezierSegment> route)
    {
        Edge = edge;
        Route = route;
    }

    /// <summary>Gets the edge.</summary>
    public TEdge Edge { get; }

    /// <summary>
    /// Gets the route as connected cubic Bézier pieces, in order from the source end to the target end. Every piece
    /// starts where the previous one ends.
    /// </summary>
    public IReadOnlyList<BezierSegment> Route { get; }

    /// <summary>Gets the point where the route leaves the source vertex.</summary>
    public LayoutPoint Start => Route[0].Start;

    /// <summary>Gets the point where the route reaches the target vertex; an arrowhead, if drawn, points here.</summary>
    public LayoutPoint End => Route[^1].End;
}
