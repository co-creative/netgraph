namespace Net.Code.Graph.Algorithms.RandomWalks;

/// <summary>
/// A random walk: the vertices it visited, in order, and the edges it took between them.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class RandomWalkResult<TVertex, TEdge>
{
    internal RandomWalkResult(TVertex[] vertices, TEdge[] edges)
    {
        Vertices = ReadOnlyResults.List(vertices);
        Edges = ReadOnlyResults.List(edges);
    }

    /// <summary>
    /// Gets the visited vertices in order, starting with the start vertex; a vertex appears once per visit.
    /// </summary>
    public IReadOnlyList<TVertex> Vertices { get; }

    /// <summary>
    /// Gets the edges taken, one fewer than <see cref="Vertices"/>: edge <c>i</c> leads from vertex <c>i</c> to
    /// vertex <c>i + 1</c>.
    /// </summary>
    public IReadOnlyList<TEdge> Edges { get; }

    /// <summary>
    /// Gets the number of steps taken, which is the number of edges.
    /// </summary>
    public int StepCount => Edges.Count;

    /// <summary>
    /// Gets the vertex where the walk ended.
    /// </summary>
    public TVertex End => Vertices[^1];
}
