namespace Net.Code.Graph.Msagl;

/// <summary>
/// A width and height in layout units.
/// </summary>
/// <param name="Width">The horizontal extent.</param>
/// <param name="Height">The vertical extent.</param>
public readonly record struct LayoutSize(double Width, double Height);
