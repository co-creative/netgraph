namespace Net.Code.Graph.Serialization;

/// <summary>
/// A text format for graphs that <see cref="GraphReader"/> reads and <see cref="GraphWriter"/> writes.
/// </summary>
public enum GraphFormat
{
    /// <summary>GraphML, the XML format for graphs.</summary>
    GraphMl,

    /// <summary>The DOT language of Graphviz.</summary>
    Dot,

    /// <summary>Graph Modelling Language (GML).</summary>
    Gml,
}
