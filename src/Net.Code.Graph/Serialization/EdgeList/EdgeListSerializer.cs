using System.Text;

namespace Net.Code.Graph.Serialization.EdgeList;

/// <summary>
/// Reads and writes edge lists: RFC 4180 tables with a header row, comma-separated, or tab-separated when the header
/// line has a tab and no comma.
/// </summary>
/// <remarks>
/// The edge table needs <c>source</c> and <c>target</c> columns and the optional vertex table an <c>id</c> column; these
/// names are matched ignoring case. Every other column is an attribute named by its header, and empty cells are left
/// out. Blank lines and a leading byte order mark are ignored. Errors name the table and the physical line, which
/// counts the line breaks inside quoted cells.
/// </remarks>
internal static class EdgeListSerializer
{
    private const string EdgeTable = "Edge list";
    private const string VertexTable = "Vertex table";

    /// <summary>Reads an edge table and, optionally, a vertex table.</summary>
    /// <param name="edges">The edge table.</param>
    /// <param name="vertices">The vertex table, or <see langword="null"/>.</param>
    /// <param name="directed">Whether the graph is directed.</param>
    /// <returns>The graph, its attributes and its direction.</returns>
    /// <exception cref="FormatException">A table is not a valid edge list or vertex table.</exception>
    public static GraphReader.ParsedTextGraph Read(string edges, string? vertices, bool directed)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var vertexDataById = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        if (vertices is not null)
        {
            ReadVertices(vertices, ids, vertexDataById);
        }

        var vertexTableGiven = vertices is not null;
        var lookup = ids.GetAlternateLookup<ReadOnlySpan<char>>();
        var reader = new DelimitedTextReader(edges, EdgeTable);
        var header = ReadHeader(ref reader, EdgeTable, ["source", "target"]);
        var sourceColumn = header.Required[0];
        var targetColumn = header.Required[1];
        var cells = new List<Cell>(header.Names.Length);
        var result = new List<AttributedEdge>();
        while (reader.TryReadRecord(cells))
        {
            RequireCellCount(cells, header.Names.Length, reader.RecordLine, EdgeTable);
            var source = Vertex(ref reader, cells[sourceColumn], "source");
            var target = Vertex(ref reader, cells[targetColumn], "target");
            result.Add(new AttributedEdge(source, target, Attributes(ref reader, cells, header)));
        }

        return new GraphReader.ParsedTextGraph(directed, vertexDataById, result, new Dictionary<string, string>(StringComparer.Ordinal));

        string Vertex(ref DelimitedTextReader reader, Cell cell, string column)
        {
            if (cell.Length == 0)
            {
                throw Error(EdgeTable, reader.RecordLine, $"the '{column}' cell is empty.");
            }

            if (!cell.HasEscapedQuotes && lookup.TryGetValue(reader.Span(cell), out var known))
            {
                return known;
            }

            var id = reader.Text(cell);
            if (ids.TryGetValue(id, out known))
            {
                return known;
            }

            if (vertexTableGiven)
            {
                throw Error(EdgeTable, reader.RecordLine, $"{column} '{id}' is not in the vertex table.");
            }

            ids.Add(id);
            return id;
        }
    }

    /// <summary>Tells whether the first line of a text is an edge list header.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when the first record has <c>source</c> and <c>target</c> cells.</returns>
    public static bool LooksLikeEdgeList(string text)
    {
        try
        {
            var reader = new DelimitedTextReader(text, EdgeTable);
            ReadHeader(ref reader, EdgeTable, ["source", "target"]);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>Writes the edges of a document as an edge table.</summary>
    /// <param name="document">The graph and its attributes.</param>
    /// <returns>The table, with <c>\n</c> line breaks.</returns>
    public static string WriteEdges(GraphDocument document)
    {
        var names = ColumnNames(document.Edges.Select(edge => edge.Attributes), "source", "target");
        var text = new StringBuilder();
        WriteRow(text, ["source", "target", .. names]);
        var row = new string[names.Count + 2];
        foreach (var edge in document.Edges)
        {
            row[0] = edge.Source;
            row[1] = edge.Target;
            for (var index = 0; index < names.Count; index++)
            {
                row[index + 2] = edge.Attributes.GetValueOrDefault(names[index]) ?? string.Empty;
            }

            WriteRow(text, row);
        }

        return text.ToString();
    }

    /// <summary>Writes every vertex of a document and its attributes as a vertex table.</summary>
    /// <param name="document">The graph and its attributes.</param>
    /// <returns>The table, with <c>\n</c> line breaks.</returns>
    public static string WriteVertices(GraphDocument document)
    {
        var attributes = document.Vertices.Select(vertex => document.VertexAttributes.GetValueOrDefault(vertex) ?? EmptyAttributes).ToArray();
        var names = ColumnNames(attributes, "id");
        var text = new StringBuilder();
        WriteRow(text, ["id", .. names]);
        var row = new string[names.Count + 1];
        for (var vertex = 0; vertex < attributes.Length; vertex++)
        {
            row[0] = document.Vertices[vertex];
            for (var index = 0; index < names.Count; index++)
            {
                row[index + 1] = attributes[vertex].GetValueOrDefault(names[index]) ?? string.Empty;
            }

            WriteRow(text, row);
        }

        return text.ToString();
    }

    private static void ReadVertices(
        string vertices,
        HashSet<string> ids,
        Dictionary<string, IReadOnlyDictionary<string, string>> vertexDataById)
    {
        var reader = new DelimitedTextReader(vertices, VertexTable);
        var header = ReadHeader(ref reader, VertexTable, ["id"]);
        var idColumn = header.Required[0];
        var cells = new List<Cell>(header.Names.Length);
        while (reader.TryReadRecord(cells))
        {
            RequireCellCount(cells, header.Names.Length, reader.RecordLine, VertexTable);
            if (cells[idColumn].Length == 0)
            {
                throw Error(VertexTable, reader.RecordLine, "the 'id' cell is empty.");
            }

            var id = reader.Text(cells[idColumn]);
            if (!ids.Add(id))
            {
                throw Error(VertexTable, reader.RecordLine, $"vertex '{id}' is listed twice.");
            }

            vertexDataById[id] = Attributes(ref reader, cells, header);
        }
    }

    private static Header ReadHeader(ref DelimitedTextReader reader, string table, scoped ReadOnlySpan<string> required)
    {
        var cells = new List<Cell>();
        if (!reader.TryReadRecord(cells))
        {
            throw Error(table, 1, $"the header row with {Quoted(required)} columns is missing.");
        }

        var line = reader.RecordLine;
        var names = new string[cells.Count];
        var columns = new int[required.Length];
        columns.AsSpan().Fill(-1);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < cells.Count; index++)
        {
            var name = reader.Text(cells[index]);
            var reserved = IndexOf(required, name);
            if (reserved >= 0)
            {
                if (columns[reserved] >= 0)
                {
                    throw Error(table, line, $"the '{required[reserved]}' column appears twice.");
                }

                columns[reserved] = index;
                name = required[reserved];
            }
            else if (!seen.Add(name))
            {
                throw Error(table, line, $"the '{name}' column appears twice.");
            }

            names[index] = name;
        }

        if (columns.Contains(-1))
        {
            var hint = cells.Count == 1 && names[0].Contains(';', StringComparison.Ordinal)
                ? " The header has one column; if the file uses semicolons, save it with commas or tabs."
                : string.Empty;
            throw Error(table, line, $"the header must have {Quoted(required)} columns.{hint}");
        }

        return new Header(names, columns);
    }

    private static Dictionary<string, string> Attributes(ref DelimitedTextReader reader, List<Cell> cells, Header header)
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < cells.Count; index++)
        {
            if (cells[index].Length > 0 && !header.Required.Contains(index))
            {
                attributes[header.Names[index]] = reader.Text(cells[index]);
            }
        }

        return attributes;
    }

    private static void RequireCellCount(List<Cell> cells, int expected, int line, string table)
    {
        if (cells.Count != expected)
        {
            throw Error(table, line, $"the row has {cells.Count} cells, but the header has {expected}.");
        }
    }

    private static int IndexOf(ReadOnlySpan<string> names, string name)
    {
        for (var index = 0; index < names.Length; index++)
        {
            if (names[index].Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private static List<string> ColumnNames(IEnumerable<IReadOnlyDictionary<string, string>> rows, params ReadOnlySpan<string> reserved)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            foreach (var name in row.Keys)
            {
                if (IndexOf(reserved, name) < 0 && seen.Add(name))
                {
                    names.Add(name);
                }
            }
        }

        return names;
    }

    private static void WriteRow(StringBuilder text, ReadOnlySpan<string> cells)
    {
        for (var index = 0; index < cells.Length; index++)
        {
            if (index > 0)
            {
                text.Append(',');
            }

            var cell = cells[index];
            if (cell.AsSpan().IndexOfAny(",\"\r\n") >= 0)
            {
                text.Append('"').Append(cell.Replace("\"", "\"\"", StringComparison.Ordinal)).Append('"');
            }
            else
            {
                text.Append(cell);
            }
        }

        text.Append('\n');
    }

    private static string Quoted(ReadOnlySpan<string> names) =>
        names.Length == 1 ? $"an '{names[0]}'" : $"'{names[0]}' and '{names[1]}'";

    private static FormatException Error(string table, int line, string message) => new($"{table} line {line}: {message}");

    private static readonly IReadOnlyDictionary<string, string> EmptyAttributes = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>The column names of a table and the column indexes of its required columns.</summary>
    private sealed record Header(string[] Names, int[] Required);

    /// <summary>A cell of a record: its range in the text, without the quotes of a quoted cell.</summary>
    private readonly record struct Cell(int Start, int Length, bool HasEscapedQuotes);

    /// <summary>
    /// Reads RFC 4180 records from text without copying it: each record is a list of cell ranges, and a cell becomes a
    /// string only when the caller keeps it.
    /// </summary>
    private ref struct DelimitedTextReader
    {
        private readonly ReadOnlySpan<char> _text;
        private readonly string _table;
        private readonly char _delimiter;
        private int _position;
        private int _line;

        public DelimitedTextReader(string text, string table)
        {
            _text = text.AsSpan();
            _table = table;
            if (_text.StartsWith('\uFEFF'))
            {
                _position = 1;
            }

            var firstLine = _text[_position..].TrimStart("\r\n");
            var end = firstLine.IndexOfAny('\r', '\n');
            if (end >= 0)
            {
                firstLine = firstLine[..end];
            }

            _delimiter = firstLine.Contains('\t') && !firstLine.Contains(',') ? '\t' : ',';
            _line = 1;
        }

        /// <summary>Gets the physical line on which the last record read starts.</summary>
        public int RecordLine { get; private set; }

        public readonly ReadOnlySpan<char> Span(Cell cell) => _text.Slice(cell.Start, cell.Length);

        public readonly string Text(Cell cell)
        {
            var span = Span(cell);
            return cell.HasEscapedQuotes ? span.ToString().Replace("\"\"", "\"", StringComparison.Ordinal) : span.ToString();
        }

        /// <summary>Reads the next record that is not a blank line.</summary>
        /// <param name="cells">Receives the cells of the record.</param>
        /// <returns><see langword="false"/> at the end of the text.</returns>
        public bool TryReadRecord(List<Cell> cells)
        {
            while (_position < _text.Length)
            {
                cells.Clear();
                RecordLine = _line;
                ReadRecord(cells);
                if (cells.Count > 1 || cells[0].Length > 0 || cells[0].HasEscapedQuotes)
                {
                    return true;
                }
            }

            return false;
        }

        private void ReadRecord(List<Cell> cells)
        {
            while (true)
            {
                cells.Add(_position < _text.Length && _text[_position] == '"' ? ReadQuoted() : ReadUnquoted());
                if (_position >= _text.Length)
                {
                    return;
                }

                var next = _text[_position++];
                if (next == _delimiter)
                {
                    continue;
                }

                if (next == '\r' && _position < _text.Length && _text[_position] == '\n')
                {
                    _position++;
                }

                _line++;
                return;
            }
        }

        private Cell ReadUnquoted()
        {
            var start = _position;
            var length = _text[start..].IndexOfAny(_delimiter, '\r', '\n');
            _position = length < 0 ? _text.Length : start + length;
            return new Cell(start, _position - start, HasEscapedQuotes: false);
        }

        private Cell ReadQuoted()
        {
            var startLine = _line;
            var start = ++_position;
            var escaped = false;
            while (true)
            {
                var quote = _text[_position..].IndexOf('"');
                if (quote < 0)
                {
                    throw Error(_table, startLine, "a quoted cell is not closed.");
                }

                _line += _text.Slice(_position, quote).Count('\n');
                _position += quote + 1;
                if (_position < _text.Length && _text[_position] == '"')
                {
                    escaped = true;
                    _position++;
                    continue;
                }

                var cell = new Cell(start, _position - 1 - start, escaped);
                if (_position < _text.Length && _text[_position] != _delimiter && _text[_position] is not '\r' and not '\n')
                {
                    throw Error(_table, _line, "a closing quote must end its cell.");
                }

                return cell;
            }
        }
    }
}
