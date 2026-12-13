namespace Net.Code.Graph.Msagl;

/// <summary>
/// The MSAGL algorithm that places the vertices.
/// </summary>
public enum MsaglLayoutAlgorithm
{
    /// <summary>
    /// Layered (Sugiyama) layout: vertices sit in layers so that most edges point the same way, with few crossings.
    /// Suits directed graphs, hierarchies and dependency graphs.
    /// </summary>
    Layered,

    /// <summary>
    /// Multidimensional scaling (MDS): the distance between two vertices follows the number of edges between them.
    /// Suits undirected graphs and networks without a direction of flow.
    /// </summary>
    MultidimensionalScaling,

    /// <summary>
    /// Force-directed layout (MSAGL's fast incremental layout): edges pull, vertices push apart, and overlaps are
    /// removed.
    /// </summary>
    ForceDirected,
}
