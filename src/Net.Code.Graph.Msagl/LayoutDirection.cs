namespace Net.Code.Graph.Msagl;

/// <summary>
/// The direction in which the edges of a layered layout point.
/// </summary>
public enum LayoutDirection
{
    /// <summary>Sources at the top, edges pointing down.</summary>
    TopToBottom,

    /// <summary>Sources at the left, edges pointing right.</summary>
    LeftToRight,

    /// <summary>Sources at the bottom, edges pointing up.</summary>
    BottomToTop,

    /// <summary>Sources at the right, edges pointing left.</summary>
    RightToLeft,
}
