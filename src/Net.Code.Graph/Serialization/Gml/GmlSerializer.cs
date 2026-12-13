using System.Globalization;
using System.Text;

namespace Net.Code.Graph.Serialization.Gml;

/// <summary>
/// Writes graphs as Graph Modelling Language (GML); <see cref="GraphReader"/> reads it.
/// </summary>
/// <remarks>
/// Each vertex becomes a <c>node</c> record whose <c>id</c> is the vertex id, written as a number when it is an
/// integer and as a string otherwise, and each edge an <c>edge</c> record with <c>source</c> and <c>target</c>.
/// Attribute values that are numbers are written as numbers; other values are quoted, with quotes, ampersands and
/// non-ASCII characters written as HTML entities, as GML requires. Attribute names must be letters and digits,
/// starting with a letter.
/// </remarks>
public static class GmlSerializer
{
    /// <summary>
    /// Writes a directed graph as GML.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to write.</param>
    /// <param name="vertexIdSelector">Maps vertices to GML node ids; they must be unique and non-empty.</param>
    /// <param name="options">Optional attributes for the graph, its vertices and its edges.</param>
    /// <returns>GML text.</returns>
    public static string WriteDirected<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector,
        GmlWriteOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);
        return Write(graph.Vertices, graph.Edges, graph.VertexComparer, directed: true, vertexIdSelector, options);
    }

    /// <summary>
    /// Writes an undirected graph as GML.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to write.</param>
    /// <param name="vertexIdSelector">Maps vertices to GML node ids; they must be unique and non-empty.</param>
    /// <param name="options">Optional attributes for the graph, its vertices and its edges.</param>
    /// <returns>GML text.</returns>
    public static string WriteUndirected<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector,
        GmlWriteOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);
        return Write(graph.Vertices, graph.Edges, graph.VertexComparer, directed: false, vertexIdSelector, options);
    }

    private static string Write<TVertex, TEdge>(
        IEnumerable<TVertex> vertices,
        IEnumerable<TEdge> edges,
        IEqualityComparer<TVertex> comparer,
        bool directed,
        Func<TVertex, string> vertexIdSelector,
        GmlWriteOptions<TVertex, TEdge>? options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var ids = new Dictionary<TVertex, string>(comparer);
        var used = new HashSet<string>(StringComparer.Ordinal);
        var text = new StringBuilder();
        text.AppendLine("graph [");
        text.Append("  directed ").AppendLine(directed ? "1" : "0");
        AppendAttributes(text, "  ", options?.GraphAttributes, nameof(options), "directed", "node", "edge");

        void Node(TVertex vertex)
        {
            if (ids.ContainsKey(vertex))
            {
                return;
            }

            var id = vertexIdSelector(vertex);
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Vertex ids must be non-empty.", nameof(vertexIdSelector));
            }

            if (!used.Add(id))
            {
                throw new ArgumentException($"Vertex id '{id}' is used twice.", nameof(vertexIdSelector));
            }

            ids.Add(vertex, id);
            text.AppendLine("  node [");
            text.Append("    id ").AppendLine(Value(id));
            AppendAttributes(text, "    ", options?.VertexAttributesSelector?.Invoke(vertex), nameof(options), "id");
            text.AppendLine("  ]");
        }

        foreach (var vertex in vertices)
        {
            Node(vertex);
        }

        var edgeList = edges.ToList();
        foreach (var edge in edgeList)
        {
            Node(edge.Source);
            Node(edge.Target);
        }

        foreach (var edge in edgeList)
        {
            text.AppendLine("  edge [");
            text.Append("    source ").AppendLine(Value(ids[edge.Source]));
            text.Append("    target ").AppendLine(Value(ids[edge.Target]));
            AppendAttributes(text, "    ", options?.EdgeAttributesSelector?.Invoke(edge), nameof(options), "source", "target");
            text.AppendLine("  ]");
        }

        text.AppendLine("]");
        return text.ToString();
    }

    private static void AppendAttributes(
        StringBuilder text,
        string indent,
        IReadOnlyDictionary<string, string>? attributes,
        string parameterName,
        params string[] reserved)
    {
        if (attributes is null)
        {
            return;
        }

        foreach (var (name, value) in attributes.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (string.IsNullOrEmpty(name) || !char.IsAsciiLetter(name[0]) || !name.All(char.IsAsciiLetterOrDigit))
            {
                throw new ArgumentException($"GML attribute names must be letters and digits, starting with a letter: '{name}'.", parameterName);
            }

            if (reserved.Contains(name, StringComparer.Ordinal))
            {
                continue;
            }

            ArgumentNullException.ThrowIfNull(value, parameterName);
            text.Append(indent).Append(name).Append(' ').AppendLine(Value(value));
        }
    }

    private static string Value(string value)
    {
        if (long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _) ||
            (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) &&
             double.IsFinite(number) && value.Contains('.', StringComparison.Ordinal) && !value.Contains(' ', StringComparison.Ordinal)))
        {
            return value;
        }

        var quoted = new StringBuilder(value.Length + 2).Append('"');
        foreach (var rune in value.EnumerateRunes())
        {
            _ = rune.Value switch
            {
                '"' => quoted.Append("&quot;"),
                '&' => quoted.Append("&amp;"),
                > 0x7f => quoted.Append(CultureInfo.InvariantCulture, $"&#{rune.Value};"),
                _ => quoted.Append((char)rune.Value),
            };
        }

        return quoted.Append('"').ToString();
    }
}
