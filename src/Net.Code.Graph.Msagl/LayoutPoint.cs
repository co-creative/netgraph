namespace Net.Code.Graph.Msagl;

/// <summary>
/// A point of a <see cref="GraphLayout{TVertex, TEdge}"/>, in layout units: x grows to the right and y grows down.
/// </summary>
/// <param name="X">The horizontal coordinate.</param>
/// <param name="Y">The vertical coordinate.</param>
public readonly record struct LayoutPoint(double X, double Y);
