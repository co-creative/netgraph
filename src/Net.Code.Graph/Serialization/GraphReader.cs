using System.Text;
using System.Xml;
using System.Xml.Linq;
using Net.Code.Graph.Serialization.EdgeList;
using Net.Code.Graph.Serialization.GraphMl;
using Net.Code.Graph.Serialization.Json;

namespace Net.Code.Graph.Serialization;

/// <summary>
/// Reads GraphML, DOT, GML, JSON Graph Format and edge-list text into a <see cref="GraphDocument"/>, with string vertex
/// ids and every attribute of the file. The <c>graph</c> tool and the playground read files with it.
/// </summary>
/// <remarks>
/// DOT support covers the graph language of Graphviz: <c>graph</c> and <c>digraph</c>, <c>strict</c>, node and edge
/// statements with attribute lists, edge chains such as <c>a -&gt; b -&gt; c</c>, quoted, numeric and HTML ids,
/// comments, and default <c>node</c>/<c>edge</c> attributes. Subgraphs contribute their vertices and edges. GML support
/// covers <c>graph</c> with <c>node</c> (<c>id</c>, <c>label</c>) and <c>edge</c> (<c>source</c>, <c>target</c>) records
/// and their scalar attributes. JSON Graph Format support covers version 2 documents with a single <c>graph</c> object:
/// node labels and metadata become vertex attributes, edge ids, labels, relations and metadata become edge attributes,
/// and nested metadata values are kept as their JSON text.
/// </remarks>
public static class GraphReader
{
    /// <summary>
    /// Reads a graph, detecting the format from the file name or from the text.
    /// </summary>
    /// <param name="text">The graph text.</param>
    /// <param name="fileName">
    /// The file the text came from, whose extension (<c>.graphml</c>, <c>.xml</c>, <c>.dot</c>, <c>.gv</c>, <c>.gml</c>,
    /// <c>.json</c>, <c>.csv</c>, <c>.tsv</c>) decides the format; <see langword="null"/> to detect it from the text alone.
    /// </param>
    /// <returns>The graph and its attributes.</returns>
    /// <exception cref="NotSupportedException">The format cannot be determined.</exception>
    /// <exception cref="FormatException">The text is not valid in its format.</exception>
    public static GraphDocument Read(string text, string? fileName = null) =>
        Read(text, DetectFormat(text, fileName));

    /// <summary>
    /// Reads a graph in a given format.
    /// </summary>
    /// <param name="text">The graph text.</param>
    /// <param name="format">The format of the text.</param>
    /// <returns>The graph and its attributes.</returns>
    /// <exception cref="FormatException">The text is not valid in its format.</exception>
    public static GraphDocument Read(string text, GraphFormat format)
    {
        ArgumentNullException.ThrowIfNull(text);
        return format switch
        {
            GraphFormat.GraphMl => LoadGraphFromGraphMl(text),
            GraphFormat.Dot => LoadGraphFromDot(text),
            GraphFormat.Gml => LoadGraphFromGml(text),
            GraphFormat.Json => LoadGraphFromJson(text),
            GraphFormat.EdgeList => ReadEdgeList(text),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown graph format."),
        };
    }

    /// <summary>
    /// Reads an edge list: a comma- or tab-separated table with a header row that has <c>source</c> and <c>target</c>
    /// columns.
    /// </summary>
    /// <param name="edges">The edge table.</param>
    /// <param name="directed">
    /// <see langword="true"/> (the default) for a directed graph, <see langword="false"/> for an undirected one; a table
    /// cannot say which it is.
    /// </param>
    /// <returns>The graph, with every other column as an edge attribute.</returns>
    /// <exception cref="FormatException">The table is not a valid edge list; the message names the line.</exception>
    /// <remarks>
    /// The table follows RFC 4180: cells that hold a delimiter, a quote or a line break are quoted, and a quote in a
    /// quoted cell is doubled. It is tab-separated when its header line has a tab and no comma, and comma-separated
    /// otherwise. The <c>source</c> and <c>target</c> headers are matched ignoring case. Empty cells are left out, blank
    /// lines are skipped, and a row with more or fewer cells than the header is an error.
    /// </remarks>
    public static GraphDocument ReadEdgeList(string edges, bool directed = true)
    {
        ArgumentNullException.ThrowIfNull(edges);
        return LoadGraphFromEdgeList(edges, vertices: null, directed);
    }

    /// <summary>
    /// Reads an edge list together with a vertex table, which adds vertices without edges and vertex attributes.
    /// </summary>
    /// <param name="edges">The edge table, with <c>source</c> and <c>target</c> columns.</param>
    /// <param name="vertices">
    /// The vertex table, with an <c>id</c> column; every other column is a vertex attribute. The vertices keep the order
    /// of this table.
    /// </param>
    /// <param name="directed"><see langword="true"/> (the default) for a directed graph, <see langword="false"/> for an undirected one.</param>
    /// <returns>The graph, with its vertex and edge attributes.</returns>
    /// <exception cref="FormatException">
    /// A table is not valid, a vertex is listed twice, or an edge names a vertex that is not in the vertex table.
    /// </exception>
    /// <remarks>Both tables follow the rules of <see cref="ReadEdgeList(string, bool)"/>.</remarks>
    public static GraphDocument ReadEdgeList(string edges, string vertices, bool directed = true)
    {
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(vertices);
        return LoadGraphFromEdgeList(edges, vertices, directed);
    }

    /// <summary>
    /// Reads a graph from a file, detecting the format from its extension or its content.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The graph and its attributes.</returns>
    public static GraphDocument ReadFile(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        return Read(File.ReadAllText(path), Path.GetFileName(path));
    }

    /// <summary>
    /// Detects the format from the file extension, or from the text when the extension is missing or unknown.
    /// </summary>
    /// <param name="text">The graph text.</param>
    /// <param name="fileName">The file the text came from, or <see langword="null"/>.</param>
    /// <returns>The format.</returns>
    /// <exception cref="NotSupportedException">The text is not in a supported format.</exception>
    /// <remarks>
    /// Text that starts with <c>&lt;</c> is GraphML, and a JSON object with a top-level <c>graph</c> property is JSON
    /// Graph Format; otherwise the text is GML or DOT by its first keyword and bracket, or an edge list when its first
    /// line is a delimited header with <c>source</c> and <c>target</c> cells. A detected edge list is read as directed.
    /// </remarks>
    public static GraphFormat DetectFormat(string text, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        var extension = Path.GetExtension(fileName) ?? string.Empty;
        if (extension.Equals(".graphml", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".xml", StringComparison.OrdinalIgnoreCase))
        {
            return GraphFormat.GraphMl;
        }

        if (extension.Equals(".dot", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".gv", StringComparison.OrdinalIgnoreCase))
        {
            return GraphFormat.Dot;
        }

        if (extension.Equals(".gml", StringComparison.OrdinalIgnoreCase))
        {
            return GraphFormat.Gml;
        }

        if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            return GraphFormat.Json;
        }

        if (extension.Equals(".csv", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".tsv", StringComparison.OrdinalIgnoreCase))
        {
            return GraphFormat.EdgeList;
        }

        var trimmed = text.TrimStart();
        if (trimmed.StartsWith('<'))
        {
            return GraphFormat.GraphMl;
        }

        if (trimmed.StartsWith('{') && JsonGraphSerializer.LooksLikeJsonGraph(trimmed))
        {
            return GraphFormat.Json;
        }

        if (LooksLikeGml(trimmed))
        {
            return GraphFormat.Gml;
        }

        if (LooksLikeDot(SkipDotComments(trimmed)))
        {
            return GraphFormat.Dot;
        }

        if (EdgeListSerializer.LooksLikeEdgeList(text))
        {
            return GraphFormat.EdgeList;
        }

        throw new NotSupportedException(fileName is null
            ? $"Unable to determine the input format. {SupportedFormats}"
            : $"Unable to determine input format for '{fileName}'. {SupportedFormats}");
    }

    private const string SupportedFormats = "Supported formats are GraphML, DOT, GML, JSON Graph Format, and CSV or TSV edge lists.";

    internal static IReadOnlyDictionary<string, string> CopyAttributes(IReadOnlyDictionary<string, string>? attributes)
    {
        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        if (attributes is not null)
        {
            foreach (var pair in attributes)
            {
                copy[pair.Key] = pair.Value;
            }
        }

        return copy.AsReadOnly();
    }

    /// <summary>The text after the <c>//</c> and <c>/* */</c> comments it opens with, which only DOT has.</summary>
    private static string SkipDotComments(string input)
    {
        while (true)
        {
            if (input.StartsWith("//", StringComparison.Ordinal))
            {
                var end = input.IndexOf('\n', StringComparison.Ordinal);
                input = end < 0 ? string.Empty : input[(end + 1)..].TrimStart();
            }
            else if (input.StartsWith("/*", StringComparison.Ordinal))
            {
                var end = input.IndexOf("*/", 2, StringComparison.Ordinal);
                input = end < 0 ? string.Empty : input[(end + 2)..].TrimStart();
            }
            else
            {
                return input;
            }
        }
    }

    private static bool LooksLikeDot(string input)
    {
        if (input.StartsWith("digraph", StringComparison.OrdinalIgnoreCase) ||
            input.StartsWith("strict digraph", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (input.StartsWith("graph", StringComparison.OrdinalIgnoreCase) ||
            input.StartsWith("strict graph", StringComparison.OrdinalIgnoreCase))
        {
            var firstBrace = input.IndexOf('{');
            var firstBracket = input.IndexOf('[');
            return firstBrace >= 0 && (firstBracket < 0 || firstBrace < firstBracket);
        }

        return false;
    }

    private static bool LooksLikeGml(string input)
    {
        if (!input.StartsWith("graph", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var firstBrace = input.IndexOf('{');
        var firstBracket = input.IndexOf('[');
        return firstBracket >= 0 && (firstBrace < 0 || firstBracket < firstBrace);
    }

    /// <summary>
    /// Reads GraphML and names every attribute by its key's <c>attr.name</c> instead of its key id, so that
    /// <c>&lt;key id="d0" attr.name="weight"&gt;</c> gives edges a <c>weight</c> attribute.
    /// </summary>
    private static GraphDocument LoadGraphFromGraphMl(string graphMl)
    {
        var directed = DetectEdgeDefault(graphMl) switch
        {
            "directed" => true,
            "undirected" => false,
            var other => throw new NotSupportedException($"Graph edge default '{other}' is not supported."),
        };

        var vertexData = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        string Vertex(string id, IReadOnlyDictionary<string, string> data)
        {
            vertexData[id] = data;
            return id;
        }

        static AttributedEdge Edge(string source, string target, IReadOnlyDictionary<string, string> data) => new(source, target, data);

        IReadOnlyList<GraphMlDataKey> keys;
        IReadOnlyDictionary<string, string> graphData;
        IReadOnlyList<AttributedEdge> edges;
        if (directed)
        {
            var read = GraphMlSerializer.ReadDirectedWithData<string, AttributedEdge>(graphMl, Vertex, Edge, StringComparer.Ordinal);
            (keys, graphData, edges) = (read.DataKeys, read.GraphData, read.Graph.Edges);
        }
        else
        {
            var read = GraphMlSerializer.ReadUndirectedWithData<string, AttributedEdge>(graphMl, Vertex, Edge, StringComparer.Ordinal);
            (keys, graphData, edges) = (read.DataKeys, read.GraphData, read.Graph.Edges);
        }

        IReadOnlyDictionary<string, string> Named(IReadOnlyDictionary<string, string> data)
        {
            var named = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (id, value) in data)
            {
                var name = keys.FirstOrDefault(key => key.Id == id)?.AttributeName ?? id;
                named[named.ContainsKey(name) ? id : name] = value;
            }

            return named;
        }

        return CreateGraphDocument(
            GraphFormat.GraphMl,
            directed,
            vertexData.ToDictionary(pair => pair.Key, pair => Named(pair.Value), StringComparer.Ordinal),
            [.. edges.Select(edge => new AttributedEdge(edge.Source, edge.Target, Named(edge.Attributes)))],
            Named(graphData),
            keys);
    }

    private static GraphDocument LoadGraphFromDot(string dot)
    {
        ArgumentNullException.ThrowIfNull(dot);

        var parsed = Dot.DotParser.Parse(dot);
        return CreateGraphDocument(
            GraphFormat.Dot,
            parsed.IsDirected,
            parsed.VertexDataById,
            parsed.Edges,
            parsed.GraphData);
    }

    private static GraphDocument LoadGraphFromGml(string gml)
    {
        ArgumentNullException.ThrowIfNull(gml);

        var parsed = GmlDocumentParser.Parse(gml);
        return CreateGraphDocument(
            GraphFormat.Gml,
            parsed.IsDirected,
            parsed.VertexDataById,
            parsed.Edges,
            parsed.GraphData);
    }

    private static GraphDocument LoadGraphFromEdgeList(string edges, string? vertices, bool directed)
    {
        var parsed = EdgeListSerializer.Read(edges, vertices, directed);
        return CreateGraphDocument(
            GraphFormat.EdgeList,
            parsed.IsDirected,
            parsed.VertexDataById,
            parsed.Edges,
            parsed.GraphData);
    }

    private static GraphDocument LoadGraphFromJson(string json)
    {
        var parsed = JsonGraphSerializer.Read(json);
        return CreateGraphDocument(
            GraphFormat.Json,
            parsed.IsDirected,
            parsed.VertexDataById,
            parsed.Edges,
            parsed.GraphData);
    }

    private static GraphDocument CreateGraphDocument(
        GraphFormat format,
        bool isDirected,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        IReadOnlyList<AttributedEdge> edges,
        IReadOnlyDictionary<string, string> graphData,
        IReadOnlyList<GraphMlDataKey>? dataKeys = null)
    {
        var orderedVertices = new List<string>();
        var seenVertices = new HashSet<string>(StringComparer.Ordinal);
        var normalizedVertexDataById = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);

        void RegisterVertex(string vertex)
        {
            if (!seenVertices.Add(vertex))
            {
                return;
            }

            orderedVertices.Add(vertex);
            if (!vertexDataById.TryGetValue(vertex, out var data))
            {
                normalizedVertexDataById[vertex] = new Dictionary<string, string>(StringComparer.Ordinal);
                return;
            }

            normalizedVertexDataById[vertex] = CopyAttributes(data);
        }

        foreach (var pair in vertexDataById)
        {
            RegisterVertex(pair.Key);
        }

        foreach (var edge in edges)
        {
            RegisterVertex(edge.Source);
            RegisterVertex(edge.Target);
        }

        if (isDirected)
        {
            var graph = Graph.CreateDirected<string, AttributedEdge>(StringComparer.Ordinal);
            foreach (var vertex in orderedVertices)
            {
                graph.AddVertex(vertex);
            }

            foreach (var edge in edges)
            {
                graph.AddEdge(edge);
            }

            return GraphDocument.ForDirected(
                format,
                graph,
                normalizedVertexDataById,
                dataKeys ?? [],
                graphData);
        }

        var undirectedGraph = Graph.CreateUndirected<string, AttributedEdge>(StringComparer.Ordinal);
        foreach (var vertex in orderedVertices)
        {
            undirectedGraph.AddVertex(vertex);
        }

        foreach (var edge in edges)
        {
            undirectedGraph.AddEdge(edge);
        }

        return GraphDocument.ForUndirected(
            format,
            undirectedGraph,
            normalizedVertexDataById,
            dataKeys ?? [],
            graphData);
    }

    internal sealed class ParsedTextGraph(
        bool isDirected,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        IReadOnlyList<AttributedEdge> edges,
        IReadOnlyDictionary<string, string> graphData)
    {
        public bool IsDirected { get; } = isDirected;

        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> VertexDataById { get; } = vertexDataById;

        public IReadOnlyList<AttributedEdge> Edges { get; } = edges;

        public IReadOnlyDictionary<string, string> GraphData { get; } = graphData;
    }

    private static class GmlDocumentParser
    {
        public static ParsedTextGraph Parse(string input)
        {
            var tokens = Tokenize(input);
            var parser = new GmlTokenParser(tokens);
            return parser.Parse();
        }

        private static IReadOnlyList<GmlToken> Tokenize(string input)
        {
            var tokens = new List<GmlToken>();
            var index = 0;

            while (true)
            {
                SkipGmlTrivia(input, ref index);
                if (index >= input.Length)
                {
                    break;
                }

                var current = input[index];
                switch (current)
                {
                    case '[':
                        tokens.Add(new GmlToken(GmlTokenKind.LBracket, "[", index));
                        index++;
                        break;
                    case ']':
                        tokens.Add(new GmlToken(GmlTokenKind.RBracket, "]", index));
                        index++;
                        break;
                    case '"':
                        tokens.Add(ReadGmlString(input, ref index));
                        break;
                    default:
                        tokens.Add(ReadGmlWord(input, ref index));
                        break;
                }
            }

            tokens.Add(new GmlToken(GmlTokenKind.End, string.Empty, input.Length));
            return tokens;
        }

        private static void SkipGmlTrivia(string input, ref int index)
        {
            while (index < input.Length)
            {
                if (char.IsWhiteSpace(input[index]))
                {
                    index++;
                    continue;
                }

                if (input[index] == '#')
                {
                    while (index < input.Length && input[index] != '\n')
                    {
                        index++;
                    }

                    continue;
                }

                if (input[index] == '/' && index + 1 < input.Length && input[index + 1] == '/')
                {
                    index += 2;
                    while (index < input.Length && input[index] != '\n')
                    {
                        index++;
                    }

                    continue;
                }

                if (input[index] == '/' && index + 1 < input.Length && input[index + 1] == '*')
                {
                    index += 2;
                    while (index + 1 < input.Length &&
                           !(input[index] == '*' && input[index + 1] == '/'))
                    {
                        index++;
                    }

                    if (index + 1 >= input.Length)
                    {
                        throw new FormatException("Unterminated block comment in GML input.");
                    }

                    index += 2;
                    continue;
                }

                break;
            }
        }

        private static GmlToken ReadGmlWord(string input, ref int index)
        {
            var start = index;
            while (index < input.Length &&
                   !char.IsWhiteSpace(input[index]) &&
                   input[index] is not '[' and not ']')
            {
                index++;
            }

            if (index == start)
            {
                throw new FormatException($"Unexpected token '{input[index]}' in GML input.");
            }

            return new GmlToken(GmlTokenKind.Word, input[start..index], start);
        }

        private static GmlToken ReadGmlString(string input, ref int index)
        {
            var start = index;
            index++; // opening quote
            // GML has no escape sequences: a quote or a non-ASCII character is written as an HTML entity.
            var end = input.IndexOf('"', index);
            if (end >= 0)
            {
                var value = System.Net.WebUtility.HtmlDecode(input[index..end]);
                index = end + 1;
                return new GmlToken(GmlTokenKind.String, value, start);
            }

            throw new FormatException("Unterminated quoted string in GML input.");
        }

        private sealed class GmlTokenParser(IReadOnlyList<GmlToken> tokens)
        {
            private int _index;

            public ParsedTextGraph Parse()
            {
                if (!MatchWord("graph"))
                {
                    throw new FormatException("GML input must start with 'graph'.");
                }

                var graphObject = ParseObject();
                Expect(GmlTokenKind.End, "Unexpected trailing tokens after GML graph.");

                var isDirected = IsTruthy(graphObject.GetFirstScalar("directed"));
                var graphData = graphObject.GetScalarValuesExcept("directed");
                var vertexDataById = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
                var edges = new List<AttributedEdge>();

                foreach (var nodeObject in graphObject.GetObjects("node"))
                {
                    var id = nodeObject.GetFirstScalar("id");
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        throw new FormatException("Each GML node requires an 'id' value.");
                    }

                    vertexDataById[id] = nodeObject.GetScalarValuesExcept("id");
                }

                foreach (var edgeObject in graphObject.GetObjects("edge"))
                {
                    var source = edgeObject.GetFirstScalar("source");
                    var target = edgeObject.GetFirstScalar("target");
                    if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(target))
                    {
                        throw new FormatException("Each GML edge requires 'source' and 'target' values.");
                    }

                    edges.Add(new AttributedEdge(
                        source,
                        target,
                        edgeObject.GetScalarValuesExcept("source", "target")));
                }

                return new ParsedTextGraph(
                    isDirected,
                    vertexDataById,
                    edges.ToArray(),
                    graphData);
            }

            private GmlObject ParseObject()
            {
                Expect(GmlTokenKind.LBracket, "Expected '[' to start GML object.");
                var objectValue = new GmlObject();

                while (!Match(GmlTokenKind.RBracket))
                {
                    var keyToken = Peek();
                    if (keyToken.Kind is not GmlTokenKind.Word and not GmlTokenKind.String)
                    {
                        throw new FormatException($"Expected GML key at position {keyToken.Position}.");
                    }

                    var key = Consume().Value;
                    objectValue.Add(key, ParseValue());
                }

                return objectValue;
            }

            private GmlValue ParseValue()
            {
                if (Peek().Kind == GmlTokenKind.LBracket)
                {
                    return GmlValue.FromObject(ParseObject());
                }

                if (Peek().Kind is GmlTokenKind.Word or GmlTokenKind.String)
                {
                    return GmlValue.FromScalar(Consume().Value);
                }

                var token = Peek();
                throw new FormatException($"Unexpected GML value token at position {token.Position}.");
            }

            private bool MatchWord(string value) =>
                Peek().Kind == GmlTokenKind.Word &&
                Peek().Value.Equals(value, StringComparison.OrdinalIgnoreCase) &&
                Match(GmlTokenKind.Word);

            private bool Match(GmlTokenKind kind)
            {
                if (Peek().Kind != kind)
                {
                    return false;
                }

                _index++;
                return true;
            }

            private GmlToken Consume()
            {
                var token = Peek();
                _index++;
                return token;
            }

            private GmlToken Expect(GmlTokenKind kind, string message)
            {
                if (Peek().Kind != kind)
                {
                    throw new FormatException(message);
                }

                return Consume();
            }

            private GmlToken Peek(int offset = 0)
            {
                var index = _index + offset;
                if (index >= tokens.Count)
                {
                    return tokens[^1];
                }

                return tokens[index];
            }
        }

        private static bool IsTruthy(string? value) =>
            value is not null &&
            (value.Equals("1", StringComparison.Ordinal) ||
             value.Equals("true", StringComparison.OrdinalIgnoreCase));

        private sealed class GmlObject
        {
            private readonly Dictionary<string, List<GmlValue>> _values = new(StringComparer.OrdinalIgnoreCase);

            public void Add(string key, GmlValue value)
            {
                if (!_values.TryGetValue(key, out var list))
                {
                    list = [];
                    _values[key] = list;
                }

                list.Add(value);
            }

            public string? GetFirstScalar(string key)
            {
                if (!_values.TryGetValue(key, out var values))
                {
                    return null;
                }

                return values.FirstOrDefault(static value => value.Scalar is not null).Scalar;
            }

            public IEnumerable<GmlObject> GetObjects(string key)
            {
                if (!_values.TryGetValue(key, out var values))
                {
                    return [];
                }

                return values.Where(static value => value.Object is not null).Select(static value => value.Object!);
            }

            public Dictionary<string, string> GetScalarValuesExcept(params string[] excludedKeys)
            {
                var excluded = new HashSet<string>(excludedKeys, StringComparer.OrdinalIgnoreCase);
                var result = new Dictionary<string, string>(StringComparer.Ordinal);

                foreach (var pair in _values)
                {
                    if (excluded.Contains(pair.Key))
                    {
                        continue;
                    }

                    var scalar = pair.Value.FirstOrDefault(static value => value.Scalar is not null).Scalar;
                    if (scalar is null)
                    {
                        continue;
                    }

                    result[pair.Key] = scalar;
                }

                return result;
            }
        }

        private readonly record struct GmlValue(string? Scalar, GmlObject? Object)
        {
            public static GmlValue FromScalar(string scalar) => new(scalar, null);

            public static GmlValue FromObject(GmlObject value) => new(null, value);
        }

        private readonly record struct GmlToken(GmlTokenKind Kind, string Value, int Position);

        private enum GmlTokenKind
        {
            Word,
            String,
            LBracket,
            RBracket,
            End
        }
    }

    private static string DetectEdgeDefault(string graphMl)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(graphMl, LoadOptions.None);
        }
        catch (XmlException exception)
        {
            throw new FormatException("GraphML is not valid XML.", exception);
        }

        var root = document.Root;
        if (root is null || !string.Equals(root.Name.LocalName, "graphml", StringComparison.Ordinal))
        {
            throw new FormatException("GraphML root element is missing or invalid.");
        }

        var graphElements = root.Elements().Where(element => element.Name.LocalName == "graph").ToArray();
        if (graphElements.Length != 1)
        {
            throw new NotSupportedException("Exactly one <graph> element is supported.");
        }

        var edgeDefault = (string?)graphElements[0].Attribute("edgedefault");
        if (string.IsNullOrWhiteSpace(edgeDefault))
        {
            throw new FormatException("Graph edge default is required.");
        }

        if (edgeDefault.Equals("directed", StringComparison.OrdinalIgnoreCase))
        {
            return "directed";
        }

        if (edgeDefault.Equals("undirected", StringComparison.OrdinalIgnoreCase))
        {
            return "undirected";
        }

        throw new NotSupportedException($"Graph edge default '{edgeDefault}' is not supported.");
    }
}
