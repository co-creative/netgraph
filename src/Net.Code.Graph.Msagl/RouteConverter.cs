using Microsoft.Msagl.Core.Geometry;
using Microsoft.Msagl.Core.Geometry.Curves;

namespace Net.Code.Graph.Msagl;

/// <summary>
/// Turns an MSAGL curve into cubic Bézier pieces in layout coordinates.
/// </summary>
internal static class RouteConverter
{
    // Arcs and other smooth segments are split so that no piece turns by more than an eighth of a circle; the cubic
    // Hermite approximation of such a piece is within a fraction of a unit of the arc at drawing sizes.
    private const double MaximumArcPiece = Math.PI / 4;

    public static BezierSegment[] Convert(ICurve curve, Func<Point, LayoutPoint> map)
    {
        var pieces = new List<BezierSegment>();
        Append(curve, map, pieces);
        return [.. pieces];
    }

    private static void Append(ICurve curve, Func<Point, LayoutPoint> map, List<BezierSegment> pieces)
    {
        switch (curve)
        {
            case Curve composite:
                foreach (var segment in composite.Segments)
                {
                    Append(segment, map, pieces);
                }

                break;
            case LineSegment line:
                pieces.Add(Line(map(line.Start), map(line.End)));
                break;
            case CubicBezierSegment bezier:
                pieces.Add(new BezierSegment(map(bezier.B(0)), map(bezier.B(1)), map(bezier.B(2)), map(bezier.B(3))));
                break;
            case Polyline polyline:
                var points = polyline.PolylinePoints.Select(point => map(point.Point)).ToList();
                if (polyline.Closed)
                {
                    points.Add(points[0]);
                }

                for (var i = 1; i < points.Count; i++)
                {
                    pieces.Add(Line(points[i - 1], points[i]));
                }

                break;
            default:
                AppendSmooth(curve, map, pieces);
                break;
        }
    }

    private static void AppendSmooth(ICurve curve, Func<Point, LayoutPoint> map, List<BezierSegment> pieces)
    {
        var span = curve.ParEnd - curve.ParStart;
        var count = Math.Max(1, (int)Math.Ceiling(Math.Abs(span) / MaximumArcPiece));
        var step = span / count;
        for (var i = 0; i < count; i++)
        {
            var from = curve.ParStart + (i * step);
            var to = i == count - 1 ? curve.ParEnd : from + step;
            var start = curve[from];
            var end = curve[to];
            var control1 = start + (curve.Derivative(from) * ((to - from) / 3));
            var control2 = end - (curve.Derivative(to) * ((to - from) / 3));
            pieces.Add(new BezierSegment(map(start), map(control1), map(control2), map(end)));
        }
    }

    private static BezierSegment Line(LayoutPoint start, LayoutPoint end) => new(
        start,
        new LayoutPoint(start.X + ((end.X - start.X) / 3), start.Y + ((end.Y - start.Y) / 3)),
        new LayoutPoint(start.X + (2 * (end.X - start.X) / 3), start.Y + (2 * (end.Y - start.Y) / 3)),
        end);
}
