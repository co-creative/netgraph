namespace Net.Code.Graph.Msagl;

/// <summary>
/// One cubic Bézier piece of an edge route. A straight piece has its control points on the line, a third and two
/// thirds of the way along.
/// </summary>
/// <param name="Start">The point where the piece starts.</param>
/// <param name="Control1">The first control point.</param>
/// <param name="Control2">The second control point.</param>
/// <param name="End">The point where the piece ends.</param>
public readonly record struct BezierSegment(LayoutPoint Start, LayoutPoint Control1, LayoutPoint Control2, LayoutPoint End);
