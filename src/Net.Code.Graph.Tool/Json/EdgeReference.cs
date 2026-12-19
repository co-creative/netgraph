using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.Tool.Json;

/// <summary>
/// An edge of the input graph by its end vertices and its zero-based position in the input file's edge list, so that
/// parallel edges stay apart. Every payload field that refers to an edge and was added after 1.0.0 uses this shape.
/// </summary>
internal sealed record EdgeReference(string Source, string Target, int Index);

/// <summary>Finds the <see cref="EdgeReference"/> of each edge of a graph that was read from a file.</summary>
internal static class EdgeReferenceMap
{
    /// <summary>
    /// The reference of every edge of <paramref name="graph"/>, keyed by the edge instance; the readers add edges in
    /// file order, so an edge's position in <see cref="GraphDocument.Edges"/> is its position in the file. A
    /// directed or undirected copy of the graph adds the references of the edges it copies.
    /// </summary>
    public static Dictionary<AttributedEdge, EdgeReference> For(GraphDocument graph)
    {
        ArgumentNullException.ThrowIfNull(graph);

        var references = new Dictionary<AttributedEdge, EdgeReference>(graph.EdgeCount, ReferenceEqualityComparer.Instance);
        var edges = graph.Edges;
        for (var index = 0; index < edges.Count; index++)
        {
            references.Add(edges[index], new EdgeReference(edges[index].Source, edges[index].Target, index));
        }

        return references;
    }
}
