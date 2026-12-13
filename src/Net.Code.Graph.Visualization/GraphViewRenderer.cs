namespace Net.Code.Graph.Visualization;

/// <summary>
/// Chooses how the page draws the graph.
/// </summary>
public enum GraphViewRenderer
{
    /// <summary>
    /// The browser's 2D canvas for graphs below <see cref="GraphViewOptions{TVertex, TEdge}.WebGLThreshold"/>
    /// vertices plus edges, WebGL from there on.
    /// </summary>
    Automatic = 0,

    /// <summary>The browser's 2D canvas, whatever the size of the graph.</summary>
    Canvas = 1,

    /// <summary>
    /// The graphics card through WebGL 2, whatever the size of the graph. A browser without WebGL 2 falls back to the
    /// 2D canvas.
    /// </summary>
    WebGL = 2,
}
