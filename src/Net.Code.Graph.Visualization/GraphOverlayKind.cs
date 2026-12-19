namespace Net.Code.Graph.Visualization;

/// <summary>
/// What a <see cref="GraphOverlay{TVertex, TEdge}"/> shows, which decides how the page draws and describes it.
/// </summary>
public enum GraphOverlayKind
{
    /// <summary>A walk from one vertex to another, such as a shortest path.</summary>
    Path = 0,

    /// <summary>A closed walk, such as the cycle that blocks a topological order or a negative cycle.</summary>
    Cycle = 1,

    /// <summary>The edges between two sides of the graph, such as a minimum cut, with the sides as groups.</summary>
    Cut = 2,

    /// <summary>Groups of vertices, such as components, the two sides of a bipartite graph or communities.</summary>
    Partition = 3,

    /// <summary>Any set of vertices and edges, such as a spanning forest, a matching or the elements of a violation.</summary>
    Highlight = 4,
}
