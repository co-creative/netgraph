using Net.Code.Graph.Serialization.Dot;
using Net.Code.Graph.Serialization.Gml;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Serialization.Json;

namespace Net.Code.Graph.Serialization;

/// <summary>
/// Writes a <see cref="GraphDocument"/> as GraphML, DOT, GML or JSON Graph Format, with every attribute it carries;
/// together with <see cref="GraphReader"/> it converts between the formats.
/// </summary>
public static class GraphWriter
{
    /// <summary>
    /// Writes a graph document in a format.
    /// </summary>
    /// <param name="document">The graph and its attributes.</param>
    /// <param name="format">The format to write.</param>
    /// <returns>The text of the graph.</returns>
    /// <remarks>
    /// GraphML declares one string key per attribute name and element kind. DOT writes every attribute in the
    /// attribute list of its vertex or edge; the graph is named by its <c>name</c> attribute, or <c>G</c>. GML writes
    /// attributes whose names GML allows and skips the others. JSON Graph Format writes vertex labels and edge ids,
    /// labels and relations as their own properties and every other attribute as <c>metadata</c>; values that are JSON
    /// numbers or booleans are written as such, all others as strings, so the output reads back to the same text.
    /// </remarks>
    public static string Write(GraphDocument document, GraphFormat format)
    {
        ArgumentNullException.ThrowIfNull(document);
        return format switch
        {
            GraphFormat.GraphMl => WriteGraphMl(document),
            GraphFormat.Dot => WriteDot(document),
            GraphFormat.Gml => WriteGml(document),
            GraphFormat.Json => JsonGraphSerializer.Write(document),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown graph format."),
        };
    }

    private static string WriteDot(GraphDocument document)
    {
        var graphAttributes = document.GraphAttributes
            .Where(pair => pair.Key != "name")
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        var options = new DotWriteOptions<string, AttributedEdge>
        {
            GraphName = document.GraphAttributes.TryGetValue("name", out var name) && !string.IsNullOrWhiteSpace(name) ? name : "G",
            GraphAttributes = graphAttributes,
            VertexAttributesSelector = vertex => document.VertexAttributes.GetValueOrDefault(vertex) ?? Empty,
            EdgeAttributesSelector = edge => edge.Attributes,
        };
        return document.DirectedGraph is { } directed
            ? DotSerializer.WriteDirected(directed, Identity, options)
            : DotSerializer.WriteUndirected(document.UndirectedGraph!, Identity, options);
    }

    private static string WriteGml(GraphDocument document)
    {
        var options = new GmlWriteOptions<string, AttributedEdge>
        {
            GraphAttributes = GmlNamesOnly(document.GraphAttributes),
            VertexAttributesSelector = vertex => GmlNamesOnly(document.VertexAttributes.GetValueOrDefault(vertex) ?? Empty),
            EdgeAttributesSelector = edge => GmlNamesOnly(edge.Attributes),
        };
        return document.DirectedGraph is { } directed
            ? GmlSerializer.WriteDirected(directed, Identity, options)
            : GmlSerializer.WriteUndirected(document.UndirectedGraph!, Identity, options);
    }

    private static string WriteGraphMl(GraphDocument document)
    {
        var keys = new List<GraphMlDataKey>();
        var keyIds = new Dictionary<(GraphMlDataKeyTarget, string), string>();

        void Declare(GraphMlDataKeyTarget target, IEnumerable<string> names)
        {
            foreach (var name in names.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
            {
                if (!keyIds.ContainsKey((target, name)))
                {
                    var id = $"d{keys.Count}";
                    keyIds[(target, name)] = id;
                    keys.Add(new GraphMlDataKey(id, target, name));
                }
            }
        }

        Declare(GraphMlDataKeyTarget.Graph, document.GraphAttributes.Keys);
        Declare(GraphMlDataKeyTarget.Node, document.VertexAttributes.Values.SelectMany(attributes => attributes.Keys));
        Declare(GraphMlDataKeyTarget.Edge, document.Edges.SelectMany(edge => edge.Attributes.Keys));

        IReadOnlyDictionary<string, string> ByKey(GraphMlDataKeyTarget target, IReadOnlyDictionary<string, string> attributes) =>
            attributes.ToDictionary(pair => keyIds[(target, pair.Key)], pair => pair.Value, StringComparer.Ordinal);

        var options = new GraphMlWriteOptions<string, AttributedEdge>
        {
            DataKeys = keys,
            GraphData = ByKey(GraphMlDataKeyTarget.Graph, document.GraphAttributes),
            VertexDataSelector = vertex => ByKey(GraphMlDataKeyTarget.Node, document.VertexAttributes.GetValueOrDefault(vertex) ?? Empty),
            EdgeDataSelector = edge => ByKey(GraphMlDataKeyTarget.Edge, edge.Attributes),
        };
        return document.DirectedGraph is { } directed
            ? GraphMlSerializer.WriteDirected(directed, Identity, options)
            : GraphMlSerializer.WriteUndirected(document.UndirectedGraph!, Identity, options);
    }

    private static IReadOnlyDictionary<string, string> GmlNamesOnly(IReadOnlyDictionary<string, string> attributes) =>
        attributes
            .Where(pair => pair.Key.Length > 0 && char.IsAsciiLetter(pair.Key[0]) && pair.Key.All(char.IsAsciiLetterOrDigit))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

    private static string Identity(string vertex) => vertex;

    private static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>(StringComparer.Ordinal);
}
