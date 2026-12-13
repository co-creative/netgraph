namespace Net.Code.Graph.Msagl;

/// <summary>
/// How MSAGL draws the edges between the placed vertices.
/// </summary>
/// <remarks>
/// Every routing except <see cref="Splines"/> gives the same routes for the same graph and options. MSAGL's general
/// spline router can route an edge differently from one run to the next, by up to a few dozen units on a crowded
/// graph; the vertex positions do not change.
/// </remarks>
public enum MsaglEdgeRouting
{
    /// <summary>
    /// Smooth splines that follow the layers in a layered layout; straight lines in the other layouts.
    /// </summary>
    Automatic,

    /// <summary>Straight lines from box to box.</summary>
    StraightLines,

    /// <summary>Smooth curves around the vertex boxes, from MSAGL's general spline router.</summary>
    Splines,

    /// <summary>Horizontal and vertical lines with rounded corners, around the vertex boxes.</summary>
    Rectilinear,
}
