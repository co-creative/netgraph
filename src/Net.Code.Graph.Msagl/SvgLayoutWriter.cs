using System.Globalization;
using System.Security;
using System.Text;

namespace Net.Code.Graph.Msagl;

/// <summary>
/// Writes a <see cref="GraphLayout{TVertex, TEdge}"/> as SVG, with every number in the invariant culture.
/// </summary>
internal static class SvgLayoutWriter
{
    private const double Margin = 8;

    public static string Write<TVertex, TEdge>(GraphLayout<TVertex, TEdge> layout)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var svg = new StringBuilder();
        var width = layout.Size.Width + (2 * Margin);
        var height = layout.Size.Height + (2 * Margin);
        svg.Append(CultureInfo.InvariantCulture, $"""<svg xmlns="http://www.w3.org/2000/svg" width="{F(width)}" height="{F(height)}" viewBox="{F(-Margin)} {F(-Margin)} {F(width)} {F(height)}">""").Append('\n');
        if (layout.IsDirected)
        {
            svg.Append("""  <defs><marker id="arrow" viewBox="0 0 10 10" refX="10" refY="5" markerWidth="8" markerHeight="8" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#555"/></marker></defs>""").Append('\n');
        }

        svg.Append("""  <g fill="none" stroke="#555" stroke-width="1.2">""").Append('\n');
        foreach (var edge in layout.Edges)
        {
            svg.Append("    <path d=\"M").Append(P(edge.Start));
            foreach (var piece in edge.Route)
            {
                svg.Append(" C").Append(P(piece.Control1)).Append(' ').Append(P(piece.Control2)).Append(' ').Append(P(piece.End));
            }

            svg.Append(layout.IsDirected ? "\" marker-end=\"url(#arrow)\"/>" : "\"/>").Append('\n');
        }

        svg.Append("  </g>\n");
        svg.Append("""  <g font-family="sans-serif" font-size="12" text-anchor="middle">""").Append('\n');
        foreach (var vertex in layout.Vertices)
        {
            var topLeft = vertex.TopLeft;
            svg.Append(CultureInfo.InvariantCulture, $"""    <rect x="{F(topLeft.X)}" y="{F(topLeft.Y)}" width="{F(vertex.Size.Width)}" height="{F(vertex.Size.Height)}" rx="4" fill="#fff" stroke="#333"/>""").Append('\n');
            svg.Append(CultureInfo.InvariantCulture, $"""    <text x="{F(vertex.Center.X)}" y="{F(vertex.Center.Y)}" dominant-baseline="central">{SecurityElement.Escape(vertex.Label)}</text>""").Append('\n');
        }

        svg.Append("  </g>\n</svg>\n");
        return svg.ToString();
    }

    private static string P(LayoutPoint point) => $"{F(point.X)},{F(point.Y)}";

    // Adding 0.0 turns a rounded -0 into 0.
    private static string F(double value) => (Math.Round(value, 2) + 0.0).ToString("0.##", CultureInfo.InvariantCulture);
}
