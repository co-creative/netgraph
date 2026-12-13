using System.Collections;
using System.Globalization;
using System.Numerics;
using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// A path through a graph: the vertices from <see cref="Source"/> to <see cref="Target"/> (both included), the edges
/// that connect them, and the total cost.
/// </summary>
/// <remarks>
/// The path is itself the list of its vertices, so it can be indexed, counted and enumerated directly.
/// <see cref="Edges"/> always has one entry fewer than the path has vertices; it tells parallel edges apart.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
/// <typeparam name="TCost">The cost type.</typeparam>
public sealed class GraphPath<TVertex, TEdge, TCost> : IReadOnlyList<TVertex>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
    where TCost : struct, INumber<TCost>
{
    private readonly TVertex[] _vertices;
    private readonly TEdge[] _edges;
    private IReadOnlyList<TVertex>? _vertexView;
    private IReadOnlyList<TEdge>? _edgeView;

    internal GraphPath(TVertex[] vertices, TEdge[] edges, TCost cost)
    {
        _vertices = vertices;
        _edges = edges;
        Cost = cost;
    }

    /// <summary>Gets the first vertex of the path.</summary>
    public TVertex Source => _vertices[0];

    /// <summary>Gets the last vertex of the path.</summary>
    public TVertex Target => _vertices[^1];

    /// <summary>Gets the total cost of the path: the sum of its edge weights (or its number of edges when unweighted).</summary>
    public TCost Cost { get; }

    /// <summary>Gets the vertices of the path, from source to target.</summary>
    public IReadOnlyList<TVertex> Vertices => _vertexView ??= ReadOnlyResults.List(_vertices);

    /// <summary>Gets the edges of the path, in order; empty when source and target are the same vertex.</summary>
    public IReadOnlyList<TEdge> Edges => _edgeView ??= ReadOnlyResults.List(_edges);

    /// <summary>Gets the number of vertices on the path.</summary>
    public int Count => _vertices.Length;

    /// <summary>Gets the vertex at a position on the path.</summary>
    /// <param name="index">Position, 0 for the source.</param>
    public TVertex this[int index] => _vertices[index];

    /// <inheritdoc />
    public IEnumerator<TVertex> GetEnumerator() => ((IEnumerable<TVertex>)_vertices).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Returns the vertices joined by arrows, followed by the cost, for example <c>A -> B -> C (cost 7)</c>.</summary>
    public override string ToString()
    {
        var text = new System.Text.StringBuilder();
        for (var i = 0; i < _vertices.Length; i++)
        {
            if (i > 0)
            {
                text.Append(" -> ");
            }

            text.Append(CultureInfo.InvariantCulture, $"{_vertices[i]}");
        }

        return text.Append(CultureInfo.InvariantCulture, $" (cost {Cost})").ToString();
    }
}
