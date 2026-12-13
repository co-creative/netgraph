using System.Text;

namespace Net.Code.Graph.Serialization.Dot;

/// <summary>
/// Graphviz DOT serializer for directed and undirected graphs.
/// </summary>
public static class DotSerializer
{
    /// <summary>
    /// Writes a directed graph as DOT.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to write.</param>
    /// <param name="vertexIdSelector">Maps vertices to DOT ids.</param>
    /// <param name="options">Optional DOT write options.</param>
    /// <returns>DOT text.</returns>
    public static string WriteDirected<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector,
        DotWriteOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);

        return WriteGraph(
            graph.Vertices,
            graph.VertexComparer,
            graph.Edges,
            edge => edge.Source,
            edge => edge.Target,
            isDirected: true,
            vertexIdSelector,
            options);
    }

    /// <summary>
    /// Writes an undirected graph as DOT.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to write.</param>
    /// <param name="vertexIdSelector">Maps vertices to DOT ids.</param>
    /// <param name="options">Optional DOT write options.</param>
    /// <returns>DOT text.</returns>
    public static string WriteUndirected<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, string> vertexIdSelector,
        DotWriteOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(vertexIdSelector);

        return WriteGraph(
            graph.Vertices,
            graph.VertexComparer,
            graph.Edges,
            edge => edge.Source,
            edge => edge.Target,
            isDirected: false,
            vertexIdSelector,
            options);
    }

    private static string WriteGraph<TVertex, TEdge>(
        IEnumerable<TVertex> vertices,
        IEqualityComparer<TVertex> vertexComparer,
        IEnumerable<TEdge> edges,
        Func<TEdge, TVertex> sourceSelector,
        Func<TEdge, TVertex> targetSelector,
        bool isDirected,
        Func<TVertex, string> vertexIdSelector,
        DotWriteOptions<TVertex, TEdge>? options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var writeOptions = options ?? new DotWriteOptions<TVertex, TEdge>();
        if (string.IsNullOrWhiteSpace(writeOptions.GraphName))
        {
            throw new ArgumentException("Graph name must be non-empty.", nameof(options));
        }

        var graphAttributes = writeOptions.GraphAttributes ?? new Dictionary<string, string>(StringComparer.Ordinal);
        ValidateAttributes(graphAttributes, nameof(options));

        var orderedVertices = new List<TVertex>();
        var vertexIdByVertex = new Dictionary<TVertex, string>(vertexComparer);
        var usedIds = new HashSet<string>(StringComparer.Ordinal);

        void RegisterVertex(TVertex vertex)
        {
            if (vertexIdByVertex.ContainsKey(vertex))
            {
                return;
            }

            var id = vertexIdSelector(vertex);
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Vertex ids must be non-empty.", nameof(vertexIdSelector));
            }

            if (!usedIds.Add(id))
            {
                throw new ArgumentException("Vertex ids must be unique.", nameof(vertexIdSelector));
            }

            vertexIdByVertex[vertex] = id;
            orderedVertices.Add(vertex);
        }

        foreach (var vertex in vertices)
        {
            RegisterVertex(vertex);
        }

        var orderedEdges = new List<TEdge>();
        foreach (var edge in edges)
        {
            RegisterVertex(sourceSelector(edge));
            RegisterVertex(targetSelector(edge));
            orderedEdges.Add(edge);
        }

        var edgeOperator = isDirected ? "->" : "--";
        var graphType = isDirected ? "digraph" : "graph";
        var builder = new StringBuilder();
        builder.Append(graphType)
            .Append(' ')
            .Append(EscapeQuotedId(writeOptions.GraphName))
            .AppendLine(" {");

        foreach (var attribute in graphAttributes.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            builder.Append("  ")
                .Append(FormatId(attribute.Key))
                .Append('=')
                .Append(EscapeQuotedId(attribute.Value))
                .AppendLine(";");
        }

        foreach (var vertex in orderedVertices)
        {
            var vertexAttributes = BuildElementAttributes(
                vertex,
                writeOptions.VertexLabelSelector,
                writeOptions.VertexAttributesSelector,
                nameof(options));

            builder.Append("  ")
                .Append(EscapeQuotedId(vertexIdByVertex[vertex]))
                .Append(FormatAttributeBlock(vertexAttributes))
                .AppendLine(";");
        }

        foreach (var edge in orderedEdges)
        {
            var edgeAttributes = BuildElementAttributes(
                edge,
                writeOptions.EdgeLabelSelector,
                writeOptions.EdgeAttributesSelector,
                nameof(options));

            builder.Append("  ")
                .Append(EscapeQuotedId(vertexIdByVertex[sourceSelector(edge)]))
                .Append(' ')
                .Append(edgeOperator)
                .Append(' ')
                .Append(EscapeQuotedId(vertexIdByVertex[targetSelector(edge)]))
                .Append(FormatAttributeBlock(edgeAttributes))
                .AppendLine(";");
        }

        builder.AppendLine("}");
        return builder.ToString();
    }

    private static IReadOnlyDictionary<string, string> BuildElementAttributes<TElement>(
        TElement element,
        Func<TElement, string?>? labelSelector,
        Func<TElement, IReadOnlyDictionary<string, string>>? attributesSelector,
        string parameterName)
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal);

        if (attributesSelector is not null)
        {
            var selected = attributesSelector(element)
                ?? throw new ArgumentException("Attribute selector must return a non-null dictionary.", parameterName);
            ValidateAttributes(selected, parameterName);

            foreach (var pair in selected)
            {
                attributes[pair.Key] = pair.Value;
            }
        }

        if (labelSelector is not null)
        {
            var label = labelSelector(element);
            if (label is not null)
            {
                attributes["label"] = label;
            }
        }

        return attributes;
    }

    private static void ValidateAttributes(
        IReadOnlyDictionary<string, string> attributes,
        string parameterName)
    {
        foreach (var pair in attributes)
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                throw new ArgumentException("DOT attribute names must be non-empty.", parameterName);
            }

            if (pair.Value is null)
            {
                throw new ArgumentException($"DOT attribute '{pair.Key}' value must be non-null.", parameterName);
            }
        }
    }

    private static string FormatAttributeBlock(IReadOnlyDictionary<string, string> attributes)
    {
        if (attributes.Count == 0)
        {
            return string.Empty;
        }

        return " [" + string.Join(
            ", ",
            attributes
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"{FormatId(pair.Key)}={EscapeQuotedId(pair.Value)}")) + "]";
    }

    private static string FormatId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("DOT identifiers must be non-empty.", nameof(value));
        }

        if (IsSimpleId(value))
        {
            return value;
        }

        return EscapeQuotedId(value);
    }

    private static bool IsSimpleId(string value)
    {
        if (value.Length == 0)
        {
            return false;
        }

        var first = value[0];
        if (!char.IsLetter(first) && first != '_')
        {
            return false;
        }

        for (var i = 1; i < value.Length; i++)
        {
            var character = value[i];
            if (!char.IsLetterOrDigit(character) && character != '_')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Quotes an id as Graphviz reads it: a quote becomes <c>\"</c>, and other backslashes stay, so escape sequences
    /// such as <c>\n</c> in labels keep their Graphviz meaning.
    /// </summary>
    private static string EscapeQuotedId(string value) =>
        $"\"{value.Replace("\"", "\\\"", StringComparison.Ordinal)}\"";
}
