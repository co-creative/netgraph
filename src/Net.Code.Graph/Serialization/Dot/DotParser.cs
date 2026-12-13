using System.Text;

namespace Net.Code.Graph.Serialization.Dot;

/// <summary>
/// Parses the DOT language of Graphviz into vertices, edges and attributes.
/// </summary>
/// <remarks>
/// Follows the grammar at https://graphviz.org/doc/info/lang.html: <c>strict</c>, <c>graph</c>/<c>digraph</c>, node,
/// edge and attribute statements, <c>ID = ID</c>, named and anonymous subgraphs (also as edge endpoints), default
/// <c>node</c> and <c>edge</c> attributes scoped to their subgraph, ports (ignored), quoted strings with <c>+</c>
/// concatenation, HTML strings and comments. Attributes of subgraphs are not kept.
/// </remarks>
internal sealed class DotParser
{
    private readonly List<Token> _tokens;
    private readonly Dictionary<string, Dictionary<string, string>> _vertices = new(StringComparer.Ordinal);
    private readonly List<(string Source, string Target, Dictionary<string, string> Attributes)> _edges = [];
    private readonly Dictionary<string, string> _graphAttributes = new(StringComparer.Ordinal);
    private int _index;
    private bool _directed;

    private DotParser(List<Token> tokens)
    {
        _tokens = tokens;
    }

    private enum Kind
    {
        Id,
        LBrace,
        RBrace,
        LBracket,
        RBracket,
        Equal,
        Semicolon,
        Comma,
        Colon,
        DirectedArrow,
        UndirectedArrow,
        End,
    }

    public static GraphReader.ParsedTextGraph Parse(string text)
    {
        var parser = new DotParser(Tokenize(text));
        return parser.ParseGraph();
    }

    private GraphReader.ParsedTextGraph ParseGraph()
    {
        var strict = MatchKeyword("strict");
        if (MatchKeyword("digraph"))
        {
            _directed = true;
        }
        else if (!MatchKeyword("graph"))
        {
            throw Error("DOT input must start with 'graph' or 'digraph'.");
        }

        if (Peek().Kind == Kind.Id)
        {
            Consume();
        }

        Expect(Kind.LBrace, "Expected '{' to start the DOT graph body.");
        ParseStatements(new Scope(null), topLevel: true);
        Expect(Kind.End, "Unexpected text after the end of the DOT graph.");

        var edges = strict ? MergeParallelEdges() : _edges;
        return new GraphReader.ParsedTextGraph(
            _directed,
            _vertices.ToDictionary(pair => pair.Key, pair => (IReadOnlyDictionary<string, string>)pair.Value, StringComparer.Ordinal),
            [.. edges.Select(edge => new AttributedEdge(edge.Source, edge.Target, edge.Attributes))],
            _graphAttributes);
    }

    /// <summary>Parses statements up to the closing brace, which it consumes, and returns the vertices they mention.</summary>
    private List<string> ParseStatements(Scope scope, bool topLevel)
    {
        var mentioned = new List<string>();
        while (!Match(Kind.RBrace))
        {
            if (Peek().Kind == Kind.End)
            {
                throw Error("Missing '}' at the end of the DOT graph or subgraph.");
            }

            if (!Match(Kind.Semicolon))
            {
                ParseStatement(scope, topLevel, mentioned);
                Match(Kind.Semicolon);
            }
        }

        return mentioned;
    }

    private void ParseStatement(Scope scope, bool topLevel, List<string> mentioned)
    {
        if (IsKeyword("graph") || IsKeyword("node") || IsKeyword("edge"))
        {
            var kind = Consume().Value.ToLowerInvariant();
            var attributes = ParseAttributeLists();
            var target = kind switch
            {
                "node" => scope.NodeDefaults,
                "edge" => scope.EdgeDefaults,
                _ => topLevel ? _graphAttributes : null,
            };
            Merge(target, attributes);
            return;
        }

        if (Peek().Kind == Kind.Id && Peek(1).Kind == Kind.Equal)
        {
            var name = Consume().Value;
            Consume();
            var value = ExpectId();
            if (topLevel)
            {
                _graphAttributes[name] = value;
            }

            return;
        }

        var first = ParseEndpoint(scope, mentioned);
        if (Peek().Kind is Kind.DirectedArrow or Kind.UndirectedArrow)
        {
            var endpoints = new List<List<string>> { first };
            while (Peek().Kind is Kind.DirectedArrow or Kind.UndirectedArrow)
            {
                var arrow = Consume();
                if ((arrow.Kind == Kind.DirectedArrow) != _directed)
                {
                    throw Error(_directed
                        ? $"A digraph uses '->' for edges, not '--' (position {arrow.Position})."
                        : $"A graph uses '--' for edges, not '->' (position {arrow.Position}).");
                }

                endpoints.Add(ParseEndpoint(scope, mentioned));
            }

            var attributes = ParseAttributeLists();
            for (var i = 0; i + 1 < endpoints.Count; i++)
            {
                foreach (var source in endpoints[i])
                {
                    foreach (var target in endpoints[i + 1])
                    {
                        var edgeAttributes = new Dictionary<string, string>(scope.EffectiveEdgeDefaults(), StringComparer.Ordinal);
                        Merge(edgeAttributes, attributes);
                        _edges.Add((source, target, edgeAttributes));
                    }
                }
            }

            return;
        }

        if (first.Count == 1 && !scope.LastEndpointWasSubgraph)
        {
            Merge(_vertices[first[0]], ParseAttributeLists());
        }
    }

    /// <summary>Parses a vertex id (with an optional port) or a subgraph, and returns the vertices it stands for.</summary>
    private List<string> ParseEndpoint(Scope scope, List<string> mentioned)
    {
        if (IsKeyword("subgraph") || Peek().Kind == Kind.LBrace)
        {
            if (MatchKeyword("subgraph") && Peek().Kind == Kind.Id)
            {
                Consume();
            }

            Expect(Kind.LBrace, "Expected '{' to start a DOT subgraph.");
            var inner = ParseStatements(new Scope(scope), topLevel: false);
            mentioned.AddRange(inner);
            scope.LastEndpointWasSubgraph = true;
            return inner.Distinct(StringComparer.Ordinal).ToList();
        }

        var id = ExpectId();
        if (Match(Kind.Colon))
        {
            ExpectId();
            if (Match(Kind.Colon))
            {
                ExpectId();
            }
        }

        if (!_vertices.ContainsKey(id))
        {
            _vertices[id] = new Dictionary<string, string>(scope.EffectiveNodeDefaults(), StringComparer.Ordinal);
        }

        mentioned.Add(id);
        scope.LastEndpointWasSubgraph = false;
        return [id];
    }

    private Dictionary<string, string> ParseAttributeLists()
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
        while (Match(Kind.LBracket))
        {
            while (!Match(Kind.RBracket))
            {
                if (Peek().Kind == Kind.End)
                {
                    throw Error("Unterminated DOT attribute list.");
                }

                if (Match(Kind.Comma) || Match(Kind.Semicolon))
                {
                    continue;
                }

                var name = ExpectId();
                attributes[name] = Match(Kind.Equal) ? ExpectId() : "true";
            }
        }

        return attributes;
    }

    private List<(string Source, string Target, Dictionary<string, string> Attributes)> MergeParallelEdges()
    {
        var merged = new List<(string Source, string Target, Dictionary<string, string> Attributes)>();
        var index = new Dictionary<(string, string), int>();
        foreach (var edge in _edges)
        {
            var key = _directed || string.CompareOrdinal(edge.Source, edge.Target) <= 0
                ? (edge.Source, edge.Target)
                : (edge.Target, edge.Source);
            if (index.TryGetValue(key, out var existing))
            {
                Merge(merged[existing].Attributes, edge.Attributes);
            }
            else
            {
                index[key] = merged.Count;
                merged.Add(edge);
            }
        }

        return merged;
    }

    private static void Merge(Dictionary<string, string>? target, Dictionary<string, string> source)
    {
        if (target is null)
        {
            return;
        }

        foreach (var pair in source)
        {
            target[pair.Key] = pair.Value;
        }
    }

    private string ExpectId()
    {
        var token = Peek();
        if (token.Kind != Kind.Id)
        {
            throw Error($"Expected an identifier at position {token.Position} of the DOT input.");
        }

        return Consume().Value;
    }

    private bool IsKeyword(string keyword) =>
        Peek() is { Kind: Kind.Id, Quoted: false } token && token.Value.Equals(keyword, StringComparison.OrdinalIgnoreCase);

    private bool MatchKeyword(string keyword)
    {
        if (!IsKeyword(keyword))
        {
            return false;
        }

        _index++;
        return true;
    }

    private bool Match(Kind kind)
    {
        if (Peek().Kind != kind)
        {
            return false;
        }

        _index++;
        return true;
    }

    private void Expect(Kind kind, string message)
    {
        if (!Match(kind))
        {
            throw Error(message);
        }
    }

    private Token Peek(int offset = 0) => _tokens[Math.Min(_index + offset, _tokens.Count - 1)];

    private Token Consume() => _tokens[_index++];

    private static FormatException Error(string message) => new(message);

    private static List<Token> Tokenize(string text)
    {
        var tokens = new List<Token>();
        var index = 0;
        while (true)
        {
            SkipTrivia(text, ref index);
            if (index >= text.Length)
            {
                break;
            }

            var start = index;
            var c = text[index];
            Kind? single = c switch
            {
                '{' => Kind.LBrace,
                '}' => Kind.RBrace,
                '[' => Kind.LBracket,
                ']' => Kind.RBracket,
                '=' => Kind.Equal,
                ';' => Kind.Semicolon,
                ',' => Kind.Comma,
                ':' => Kind.Colon,
                _ => null,
            };
            if (single is { } kind)
            {
                tokens.Add(new Token(kind, c.ToString(), start, Quoted: false));
                index++;
            }
            else if (c == '-' && index + 1 < text.Length && text[index + 1] is '>' or '-')
            {
                tokens.Add(new Token(text[index + 1] == '>' ? Kind.DirectedArrow : Kind.UndirectedArrow, text.Substring(index, 2), start, Quoted: false));
                index += 2;
            }
            else if (c == '"')
            {
                var value = new StringBuilder(ReadQuoted(text, ref index));
                while (true)
                {
                    var save = index;
                    SkipTrivia(text, ref index);
                    if (index < text.Length && text[index] == '+')
                    {
                        index++;
                        SkipTrivia(text, ref index);
                        if (index < text.Length && text[index] == '"')
                        {
                            value.Append(ReadQuoted(text, ref index));
                            continue;
                        }

                        throw Error($"Expected a quoted string after '+' at position {index} of the DOT input.");
                    }

                    index = save;
                    break;
                }

                tokens.Add(new Token(Kind.Id, value.ToString(), start, Quoted: true));
            }
            else if (c == '<')
            {
                tokens.Add(new Token(Kind.Id, ReadHtml(text, ref index), start, Quoted: true));
            }
            else
            {
                tokens.Add(new Token(Kind.Id, ReadBare(text, ref index), start, Quoted: false));
            }
        }

        tokens.Add(new Token(Kind.End, string.Empty, text.Length, Quoted: false));
        return tokens;
    }

    private static void SkipTrivia(string text, ref int index)
    {
        while (index < text.Length)
        {
            var c = text[index];
            if (char.IsWhiteSpace(c))
            {
                index++;
            }
            else if (c == '#' && (index == 0 || text[index - 1] == '\n'))
            {
                SkipLine(text, ref index);
            }
            else if (c == '/' && index + 1 < text.Length && text[index + 1] == '/')
            {
                SkipLine(text, ref index);
            }
            else if (c == '/' && index + 1 < text.Length && text[index + 1] == '*')
            {
                var end = text.IndexOf("*/", index + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    throw Error("Unterminated block comment in the DOT input.");
                }

                index = end + 2;
            }
            else
            {
                break;
            }
        }
    }

    private static void SkipLine(string text, ref int index)
    {
        while (index < text.Length && text[index] != '\n')
        {
            index++;
        }
    }

    private static string ReadBare(string text, ref int index)
    {
        var start = index;
        while (index < text.Length)
        {
            var c = text[index];
            if (char.IsWhiteSpace(c) || c is '{' or '}' or '[' or ']' or '=' or ';' or ',' or ':' or '"' or '<' or '+' ||
                (c == '-' && index + 1 < text.Length && text[index + 1] is '>' or '-') ||
                (c == '/' && index + 1 < text.Length && text[index + 1] is '/' or '*'))
            {
                break;
            }

            index++;
        }

        if (index == start)
        {
            throw Error($"Unexpected character '{text[index]}' at position {index} of the DOT input.");
        }

        return text[start..index];
    }

    /// <summary>Reads a quoted string: only <c>\"</c> is an escape, and a backslash before a line break joins lines.</summary>
    private static string ReadQuoted(string text, ref int index)
    {
        var start = index;
        index++;
        var value = new StringBuilder();
        while (index < text.Length)
        {
            var c = text[index++];
            if (c == '"')
            {
                return value.ToString();
            }

            if (c == '\\' && index < text.Length)
            {
                var next = text[index];
                if (next == '"')
                {
                    value.Append('"');
                    index++;
                    continue;
                }

                if (next is '\n' or '\r')
                {
                    index += next == '\r' && index + 1 < text.Length && text[index + 1] == '\n' ? 2 : 1;
                    continue;
                }
            }

            value.Append(c);
        }

        throw Error($"Unterminated quoted string starting at position {start} of the DOT input.");
    }

    /// <summary>Reads an HTML string <c>&lt;...&gt;</c> with balanced angle brackets, keeping the inner text.</summary>
    private static string ReadHtml(string text, ref int index)
    {
        var start = index;
        var depth = 0;
        while (index < text.Length)
        {
            var c = text[index++];
            if (c == '<')
            {
                depth++;
            }
            else if (c == '>' && --depth == 0)
            {
                return text[(start + 1)..(index - 1)];
            }
        }

        throw Error($"Unterminated HTML string starting at position {start} of the DOT input.");
    }

    private sealed record Token(Kind Kind, string Value, int Position, bool Quoted);

    /// <summary>Default node and edge attributes of a graph or subgraph; a subgraph starts from its parent's.</summary>
    private sealed class Scope(Scope? parent)
    {
        public Dictionary<string, string> NodeDefaults { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, string> EdgeDefaults { get; } = new(StringComparer.Ordinal);

        public bool LastEndpointWasSubgraph { get; set; }

        public Dictionary<string, string> EffectiveNodeDefaults() => Effective(scope => scope.NodeDefaults);

        public Dictionary<string, string> EffectiveEdgeDefaults() => Effective(scope => scope.EdgeDefaults);

        private Dictionary<string, string> Effective(Func<Scope, Dictionary<string, string>> select)
        {
            var result = parent?.Effective(select) ?? new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in select(this))
            {
                result[pair.Key] = pair.Value;
            }

            return result;
        }
    }
}
