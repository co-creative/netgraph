using System.Text;
using System.Xml;
using System.Xml.Linq;
using Net.Code.Graph.Serialization.GraphMl;

namespace Net.Code.Graph.Formats;

/// <summary>
/// Reads GraphML, DOT and GML text into a <see cref="GraphDocument"/>, as the <c>graph</c> tool and the playground do.
/// </summary>
internal static class GraphDocumentReader
{
    /// <summary>
    /// Detects the format and reads the graph.
    /// </summary>
    /// <param name="input">The graph text.</param>
    /// <param name="fileName">The file the text came from, whose extension decides the format when it is known; <see langword="null"/> to detect from the text alone.</param>
    public static GraphDocument Read(string input, string? fileName = null) =>
        DetectFormat(input, fileName) switch
        {
            GraphFormat.GraphMl => LoadGraphFromGraphMl(input),
            GraphFormat.Dot => LoadGraphFromDot(input),
            GraphFormat.Gml => LoadGraphFromGml(input),
            var format => throw new NotSupportedException($"Input format '{format}' is not supported.")
        };

    /// <summary>
    /// Detects the format from the file extension, or from the text when the extension is missing or unknown.
    /// </summary>
    /// <param name="input">The graph text.</param>
    /// <param name="fileName">The file the text came from, or <see langword="null"/>.</param>
    /// <exception cref="NotSupportedException">The text is not GraphML, DOT or GML.</exception>
    public static GraphFormat DetectFormat(string input, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(input);

        var extension = Path.GetExtension(fileName) ?? string.Empty;
        if (extension.Equals(".graphml", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".xml", StringComparison.OrdinalIgnoreCase))
        {
            return GraphFormat.GraphMl;
        }

        if (extension.Equals(".dot", StringComparison.OrdinalIgnoreCase))
        {
            return GraphFormat.Dot;
        }

        if (extension.Equals(".gml", StringComparison.OrdinalIgnoreCase))
        {
            return GraphFormat.Gml;
        }

        var trimmed = input.TrimStart();
        if (trimmed.StartsWith("<", StringComparison.Ordinal))
        {
            return GraphFormat.GraphMl;
        }

        if (LooksLikeGml(trimmed))
        {
            return GraphFormat.Gml;
        }

        if (LooksLikeDot(trimmed))
        {
            return GraphFormat.Dot;
        }

        throw new NotSupportedException(fileName is null
            ? "Unable to determine the input format. Supported formats are GraphML, DOT, and GML."
            : $"Unable to determine input format for '{fileName}'. Supported formats are GraphML, DOT, and GML.");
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

    private static GraphDocument LoadGraphFromGraphMl(string graphMl)
    {
        var edgeDefault = DetectEdgeDefault(graphMl);

        if (edgeDefault.Equals("directed", StringComparison.Ordinal))
        {
            var vertexDataById = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
            var read = GraphMlSerializer.ReadDirectedWithData<string, AttributedEdge>(
                graphMl,
                (id, data) =>
                {
                    vertexDataById[id] = CopyData(data);
                    return id;
                },
                (source, target, data) => new AttributedEdge(source, target, CopyData(data)),
                StringComparer.Ordinal);

            return GraphDocument.ForDirected(
                read.Graph,
                vertexDataById,
                read.DataKeys,
                read.GraphData);
        }

        if (edgeDefault.Equals("undirected", StringComparison.Ordinal))
        {
            var vertexDataById = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
            var read = GraphMlSerializer.ReadUndirectedWithData<string, AttributedEdge>(
                graphMl,
                (id, data) =>
                {
                    vertexDataById[id] = CopyData(data);
                    return id;
                },
                (source, target, data) => new AttributedEdge(source, target, CopyData(data)),
                StringComparer.Ordinal);

            return GraphDocument.ForUndirected(
                read.Graph,
                vertexDataById,
                read.DataKeys,
                read.GraphData);
        }

        throw new NotSupportedException($"Graph edge default '{edgeDefault}' is not supported.");
    }

    private static GraphDocument LoadGraphFromDot(string dot)
    {
        ArgumentNullException.ThrowIfNull(dot);

        var parsed = DotDocumentParser.Parse(dot);
        return CreateGraphDocument(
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
            parsed.IsDirected,
            parsed.VertexDataById,
            parsed.Edges,
            parsed.GraphData);
    }

    private static GraphDocument CreateGraphDocument(
        bool isDirected,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> vertexDataById,
        IReadOnlyList<AttributedEdge> edges,
        IReadOnlyDictionary<string, string> graphData)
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

            normalizedVertexDataById[vertex] = CopyData(data);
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
                graph.AddEdge(new AttributedEdge(edge.Source, edge.Target, CopyData(edge.Data)));
            }

            return GraphDocument.ForDirected(
                graph,
                normalizedVertexDataById,
                Array.Empty<GraphMlDataKey>(),
                graphData);
        }

        var undirectedGraph = Graph.CreateUndirected<string, AttributedEdge>(StringComparer.Ordinal);
        foreach (var vertex in orderedVertices)
        {
            undirectedGraph.AddVertex(vertex);
        }

        foreach (var edge in edges)
        {
            undirectedGraph.AddEdge(new AttributedEdge(edge.Source, edge.Target, CopyData(edge.Data)));
        }

        return GraphDocument.ForUndirected(
            undirectedGraph,
            normalizedVertexDataById,
            Array.Empty<GraphMlDataKey>(),
            graphData);
    }

    private sealed class ParsedTextGraph(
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

    private static class DotDocumentParser
    {
        public static ParsedTextGraph Parse(string input)
        {
            var tokens = Tokenize(input);
            var parser = new DotTokenParser(tokens);
            return parser.Parse();
        }

        private static IReadOnlyList<DotToken> Tokenize(string input)
        {
            var tokens = new List<DotToken>();
            var index = 0;
            while (true)
            {
                SkipDotTrivia(input, ref index);
                if (index >= input.Length)
                {
                    break;
                }

                var current = input[index];
                switch (current)
                {
                    case '{':
                        tokens.Add(new DotToken(DotTokenKind.LBrace, "{", index));
                        index++;
                        break;
                    case '}':
                        tokens.Add(new DotToken(DotTokenKind.RBrace, "}", index));
                        index++;
                        break;
                    case '[':
                        tokens.Add(new DotToken(DotTokenKind.LBracket, "[", index));
                        index++;
                        break;
                    case ']':
                        tokens.Add(new DotToken(DotTokenKind.RBracket, "]", index));
                        index++;
                        break;
                    case '=':
                        tokens.Add(new DotToken(DotTokenKind.Equal, "=", index));
                        index++;
                        break;
                    case ';':
                        tokens.Add(new DotToken(DotTokenKind.Semicolon, ";", index));
                        index++;
                        break;
                    case ',':
                        tokens.Add(new DotToken(DotTokenKind.Comma, ",", index));
                        index++;
                        break;
                    case ':':
                        tokens.Add(new DotToken(DotTokenKind.Colon, ":", index));
                        index++;
                        break;
                    case '-':
                        if (index + 1 < input.Length && input[index + 1] == '>')
                        {
                            tokens.Add(new DotToken(DotTokenKind.ArrowDirected, "->", index));
                            index += 2;
                            break;
                        }

                        if (index + 1 < input.Length && input[index + 1] == '-')
                        {
                            tokens.Add(new DotToken(DotTokenKind.ArrowUndirected, "--", index));
                            index += 2;
                            break;
                        }

                        tokens.Add(ReadDotIdentifier(input, ref index));
                        break;
                    case '"':
                        tokens.Add(ReadDotString(input, ref index));
                        break;
                    default:
                        tokens.Add(ReadDotIdentifier(input, ref index));
                        break;
                }
            }

            tokens.Add(new DotToken(DotTokenKind.End, string.Empty, input.Length));
            return tokens;
        }

        private static void SkipDotTrivia(string input, ref int index)
        {
            while (index < input.Length)
            {
                if (char.IsWhiteSpace(input[index]))
                {
                    index++;
                    continue;
                }

                if (input[index] == '#' ||
                    (input[index] == '/' && index + 1 < input.Length && input[index + 1] == '/'))
                {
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
                        throw new FormatException("Unterminated block comment in DOT input.");
                    }

                    index += 2;
                    continue;
                }

                break;
            }
        }

        private static DotToken ReadDotIdentifier(string input, ref int index)
        {
            var start = index;
            while (index < input.Length &&
                   !char.IsWhiteSpace(input[index]) &&
                   input[index] is not '{' and not '}' and not '[' and not ']' and not '=' and not ';' and not ',' and not ':')
            {
                if (input[index] == '-' && index + 1 < input.Length && (input[index + 1] == '>' || input[index + 1] == '-'))
                {
                    break;
                }

                index++;
            }

            if (index == start)
            {
                throw new FormatException($"Unexpected token '{input[index]}' in DOT input.");
            }

            return new DotToken(
                DotTokenKind.Identifier,
                input[start..index],
                start);
        }

        private static DotToken ReadDotString(string input, ref int index)
        {
            var start = index;
            index++; // skip opening quote
            var builder = new StringBuilder();
            var escaped = false;

            while (index < input.Length)
            {
                var character = input[index++];
                if (escaped)
                {
                    builder.Append(character);
                    escaped = false;
                    continue;
                }

                if (character == '\\')
                {
                    escaped = true;
                    continue;
                }

                if (character == '"')
                {
                    return new DotToken(DotTokenKind.String, builder.ToString(), start);
                }

                builder.Append(character);
            }

            throw new FormatException("Unterminated quoted string in DOT input.");
        }

        private sealed class DotTokenParser(IReadOnlyList<DotToken> tokens)
        {
            private readonly Dictionary<string, Dictionary<string, string>> _vertexDataById = new(StringComparer.Ordinal);
            private readonly List<AttributedEdge> _edges = [];
            private readonly Dictionary<string, string> _graphData = new(StringComparer.Ordinal);
            private int _index;

            public ParsedTextGraph Parse()
            {
                if (MatchIdentifier("strict"))
                {
                    // strict modifier is accepted and ignored.
                }

                bool isDirected;
                if (MatchIdentifier("digraph"))
                {
                    isDirected = true;
                }
                else if (MatchIdentifier("graph"))
                {
                    isDirected = false;
                }
                else
                {
                    throw new FormatException("DOT input must start with 'graph' or 'digraph'.");
                }

                if ((Peek().Kind == DotTokenKind.Identifier || Peek().Kind == DotTokenKind.String) &&
                    Peek(1).Kind == DotTokenKind.LBrace)
                {
                    Consume();
                }

                Expect(DotTokenKind.LBrace, "Expected '{' to start DOT graph body.");
                while (!Match(DotTokenKind.RBrace))
                {
                    if (Match(DotTokenKind.Semicolon))
                    {
                        continue;
                    }

                    ParseStatement();
                    Match(DotTokenKind.Semicolon);
                }

                Expect(DotTokenKind.End, "Unexpected trailing tokens after DOT graph.");
                var normalizedVertexData = _vertexDataById.ToDictionary(
                    pair => pair.Key,
                    pair => (IReadOnlyDictionary<string, string>)new Dictionary<string, string>(pair.Value, StringComparer.Ordinal),
                    StringComparer.Ordinal);

                return new ParsedTextGraph(
                    isDirected,
                    normalizedVertexData,
                    _edges.ToArray(),
                    new Dictionary<string, string>(_graphData, StringComparer.Ordinal));
            }

            private void ParseStatement()
            {
                if (MatchIdentifier("subgraph"))
                {
                    throw new NotSupportedException("DOT subgraphs are not supported.");
                }

                if (IsIdentifier("graph") || IsIdentifier("node") || IsIdentifier("edge"))
                {
                    var scope = Consume().Value;
                    var attributes = ParseAttributeLists();
                    if (scope.Equals("graph", StringComparison.OrdinalIgnoreCase))
                    {
                        MergeAttributes(_graphData, attributes);
                    }

                    return;
                }

                var firstNode = ParseNodeIdWithOptionalPort();
                EnsureVertex(firstNode);

                if (Match(DotTokenKind.Equal))
                {
                    var value = ParseIdOrString();
                    _graphData[firstNode] = value;
                    return;
                }

                if (Peek().Kind is DotTokenKind.ArrowDirected or DotTokenKind.ArrowUndirected)
                {
                    var edgePairs = new List<(string Source, string Target)>();
                    DotTokenKind? operatorKind = null;
                    var current = firstNode;

                    while (Peek().Kind is DotTokenKind.ArrowDirected or DotTokenKind.ArrowUndirected)
                    {
                        var edgeOperator = Consume().Kind;
                        operatorKind ??= edgeOperator;
                        if (operatorKind != edgeOperator)
                        {
                            throw new FormatException("Mixed edge operators are not supported in one DOT statement.");
                        }

                        var target = ParseNodeIdWithOptionalPort();
                        EnsureVertex(target);
                        edgePairs.Add((current, target));
                        current = target;
                    }

                    var attributes = ParseAttributeLists();
                    foreach (var (source, target) in edgePairs)
                    {
                        _edges.Add(new AttributedEdge(
                            source,
                            target,
                            new Dictionary<string, string>(attributes, StringComparer.Ordinal)));
                    }

                    return;
                }

                var nodeAttributes = ParseAttributeLists();
                MergeVertexAttributes(firstNode, nodeAttributes);
            }

            private Dictionary<string, string> ParseAttributeLists()
            {
                var attributes = new Dictionary<string, string>(StringComparer.Ordinal);

                while (Match(DotTokenKind.LBracket))
                {
                    while (!Match(DotTokenKind.RBracket))
                    {
                        if (Peek().Kind == DotTokenKind.End)
                        {
                            throw new FormatException("Unterminated DOT attribute list.");
                        }

                        if (Match(DotTokenKind.Comma) || Match(DotTokenKind.Semicolon))
                        {
                            continue;
                        }

                        var key = ParseIdOrString();
                        var value = "true";
                        if (Match(DotTokenKind.Equal))
                        {
                            value = ParseIdOrString();
                        }

                        attributes[key] = value;
                        Match(DotTokenKind.Comma);
                        Match(DotTokenKind.Semicolon);
                    }
                }

                return attributes;
            }

            private string ParseNodeIdWithOptionalPort()
            {
                var nodeId = ParseIdOrString();
                while (Match(DotTokenKind.Colon))
                {
                    if (Peek().Kind is DotTokenKind.Identifier or DotTokenKind.String)
                    {
                        Consume();
                    }
                }

                return nodeId;
            }

            private string ParseIdOrString()
            {
                var token = Peek();
                if (token.Kind is not DotTokenKind.Identifier and not DotTokenKind.String)
                {
                    throw new FormatException($"Expected identifier in DOT input at position {token.Position}.");
                }

                return Consume().Value;
            }

            private bool MatchIdentifier(string value)
            {
                if (!IsIdentifier(value))
                {
                    return false;
                }

                Consume();
                return true;
            }

            private bool IsIdentifier(string value) =>
                Peek().Kind == DotTokenKind.Identifier &&
                Peek().Value.Equals(value, StringComparison.OrdinalIgnoreCase);

            private void EnsureVertex(string id)
            {
                if (_vertexDataById.ContainsKey(id))
                {
                    return;
                }

                _vertexDataById[id] = new Dictionary<string, string>(StringComparer.Ordinal);
            }

            private void MergeVertexAttributes(string id, IReadOnlyDictionary<string, string> attributes)
            {
                EnsureVertex(id);
                MergeAttributes(_vertexDataById[id], attributes);
            }

            private static void MergeAttributes(
                IDictionary<string, string> target,
                IReadOnlyDictionary<string, string> source)
            {
                foreach (var pair in source)
                {
                    target[pair.Key] = pair.Value;
                }
            }

            private bool Match(DotTokenKind kind)
            {
                if (Peek().Kind != kind)
                {
                    return false;
                }

                _index++;
                return true;
            }

            private DotToken Expect(DotTokenKind kind, string message)
            {
                if (Peek().Kind != kind)
                {
                    throw new FormatException(message);
                }

                return Consume();
            }

            private DotToken Consume()
            {
                var token = Peek();
                _index++;
                return token;
            }

            private DotToken Peek(int offset = 0)
            {
                var index = _index + offset;
                if (index >= tokens.Count)
                {
                    return tokens[^1];
                }

                return tokens[index];
            }
        }

        private readonly record struct DotToken(DotTokenKind Kind, string Value, int Position);

        private enum DotTokenKind
        {
            Identifier,
            String,
            LBrace,
            RBrace,
            LBracket,
            RBracket,
            Equal,
            Semicolon,
            Comma,
            Colon,
            ArrowDirected,
            ArrowUndirected,
            End
        }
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
            var builder = new StringBuilder();
            var escaped = false;

            while (index < input.Length)
            {
                var character = input[index++];
                if (escaped)
                {
                    builder.Append(character);
                    escaped = false;
                    continue;
                }

                if (character == '\\')
                {
                    escaped = true;
                    continue;
                }

                if (character == '"')
                {
                    return new GmlToken(GmlTokenKind.String, builder.ToString(), start);
                }

                builder.Append(character);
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

    internal static IReadOnlyDictionary<string, string> CopyData(
        IReadOnlyDictionary<string, string> data)
    {
        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in data)
        {
            copy[pair.Key] = pair.Value;
        }

        return copy;
    }
}
