namespace Net.Code.Graph.Msagl;

/// <summary>
/// Where a vertex was placed: the center and size of its box.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <param name="Vertex">The vertex.</param>
/// <param name="Label">The text of the vertex.</param>
/// <param name="Center">The center of the vertex box.</param>
/// <param name="Size">The width and height of the vertex box.</param>
public readonly record struct VertexLayout<TVertex>(TVertex Vertex, string Label, LayoutPoint Center, LayoutSize Size)
    where TVertex : notnull
{
    /// <summary>Gets the top-left corner of the vertex box.</summary>
    public LayoutPoint TopLeft => new(Center.X - (Size.Width / 2), Center.Y - (Size.Height / 2));
}
