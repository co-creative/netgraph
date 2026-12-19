using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Net.Code.Graph.Serialization.Json;

/// <summary>
/// Reads and writes JSON Graph Format (JGF) version 2 documents with a single <c>graph</c> object.
/// </summary>
/// <remarks>
/// A node's <c>label</c> and an edge's <c>id</c>, <c>label</c> and <c>relation</c> map to attributes of the same name,
/// as do the graph's <c>id</c> and <c>label</c>; every <c>metadata</c> entry is an attribute too. Strings are kept as
/// they are, numbers and booleans as their JSON text, nested objects and arrays as their JSON text, and <c>null</c>
/// entries are left out. The writer writes an attribute value that is a JSON number, <c>true</c> or <c>false</c> as that
/// JSON value and every other value as a string, so its output reads back to the same text.
/// </remarks>
internal static partial class JsonGraphSerializer
{
    private static readonly JsonDocumentOptions ReadOptions = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    private static readonly JsonWriterOptions WriteOptions = new()
    {
        Indented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Reads a JGF document.</summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The graph, its attributes and its direction.</returns>
    /// <exception cref="FormatException">The text is not a JGF document with a single graph.</exception>
    public static GraphReader.ParsedTextGraph Read(string json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, ReadOptions);
        }
        catch (JsonException exception)
        {
            throw new FormatException($"JSON Graph Format input is not valid JSON: {exception.Message}", exception);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("graph", out var graph))
            {
                throw new FormatException(
                    "JSON Graph Format input must be an object with a single 'graph' property; multi-graph documents ('graphs') are not supported.");
            }

            return ReadGraph(graph);
        }
    }

    /// <summary>Tells whether text is a JSON object with a top-level <c>graph</c> property.</summary>
    /// <param name="text">The text, starting with <c>{</c> after optional whitespace.</param>
    /// <returns><see langword="true"/> when the text is a JGF candidate.</returns>
    public static bool LooksLikeJsonGraph(string text)
    {
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(text), new JsonReaderOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip,
        });
        try
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return false;
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                if (reader.ValueTextEquals("graph"u8))
                {
                    return true;
                }

                reader.Read();
                reader.Skip();
            }
        }
        catch (JsonException)
        {
            // Not JSON: the caller tries the other formats.
        }

        return false;
    }

    /// <summary>Writes a graph document as JGF.</summary>
    /// <param name="document">The graph and its attributes.</param>
    /// <returns>The JSON text.</returns>
    public static string Write(GraphDocument document)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, WriteOptions))
        {
            writer.WriteStartObject();
            writer.WriteStartObject("graph");
            WriteNamed(writer, document.GraphAttributes, "id");
            writer.WriteBoolean("directed", document.IsDirected);
            WriteNamed(writer, document.GraphAttributes, "label");
            WriteMetadata(writer, document.GraphAttributes, "id", "label");

            writer.WriteStartObject("nodes");
            foreach (var vertex in document.Vertices)
            {
                var attributes = document.VertexAttributes.GetValueOrDefault(vertex) ?? EmptyAttributes;
                writer.WriteStartObject(vertex);
                WriteNamed(writer, attributes, "label");
                WriteMetadata(writer, attributes, "label");
                writer.WriteEndObject();
            }

            writer.WriteEndObject();

            writer.WriteStartArray("edges");
            foreach (var edge in document.Edges)
            {
                writer.WriteStartObject();
                WriteNamed(writer, edge.Attributes, "id");
                writer.WriteString("source", edge.Source);
                writer.WriteString("target", edge.Target);
                WriteNamed(writer, edge.Attributes, "relation");
                WriteNamed(writer, edge.Attributes, "label");
                WriteMetadata(writer, edge.Attributes, "id", "relation", "label");
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan) + "\n";
    }

    private static GraphReader.ParsedTextGraph ReadGraph(JsonElement graph)
    {
        RequireKind(graph, JsonValueKind.Object, "graph");

        var directed = true;
        if (graph.TryGetProperty("directed", out var directedElement))
        {
            directed = directedElement.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => throw new FormatException("'graph.directed' must be true or false."),
            };
        }

        if (graph.TryGetProperty("hyperedges", out var hyperedges) &&
            (hyperedges.ValueKind != JsonValueKind.Array || hyperedges.GetArrayLength() > 0))
        {
            throw new FormatException("JSON Graph Format hyperedges are not supported.");
        }

        var graphData = ReadAttributes(graph, "graph", "id", "label");

        var vertexDataById = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        if (graph.TryGetProperty("nodes", out var nodes))
        {
            RequireKind(nodes, JsonValueKind.Object, "graph.nodes");
            foreach (var node in nodes.EnumerateObject())
            {
                var path = $"graph.nodes.{node.Name}";
                RequireKind(node.Value, JsonValueKind.Object, path);
                vertexDataById[node.Name] = ReadAttributes(node.Value, path, "label");
            }
        }

        var edges = new List<AttributedEdge>();
        if (graph.TryGetProperty("edges", out var edgeArray))
        {
            RequireKind(edgeArray, JsonValueKind.Array, "graph.edges");
            var index = 0;
            foreach (var edge in edgeArray.EnumerateArray())
            {
                var path = $"graph.edges[{index}]";
                RequireKind(edge, JsonValueKind.Object, path);
                var source = ReadEndpoint(edge, "source", path, vertexDataById);
                var target = ReadEndpoint(edge, "target", path, vertexDataById);
                edges.Add(new AttributedEdge(source, target, ReadAttributes(edge, path, "id", "relation", "label")));
                index++;
            }
        }

        return new GraphReader.ParsedTextGraph(directed, vertexDataById, edges, graphData);
    }

    private static string ReadEndpoint(
        JsonElement edge,
        string name,
        string path,
        Dictionary<string, IReadOnlyDictionary<string, string>> vertexDataById)
    {
        if (!edge.TryGetProperty(name, out var endpoint) || endpoint.ValueKind != JsonValueKind.String)
        {
            throw new FormatException($"'{path}' must have a string '{name}'.");
        }

        var id = endpoint.GetString()!;
        return vertexDataById.ContainsKey(id)
            ? id
            : throw new FormatException($"'{path}' names {name} node '{id}', which is not in 'graph.nodes'.");
    }

    /// <summary>Reads the named scalar properties and the <c>metadata</c> entries of an element; named ones win.</summary>
    private static Dictionary<string, string> ReadAttributes(JsonElement element, string path, params ReadOnlySpan<string> names)
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
        if (element.TryGetProperty("metadata", out var metadata))
        {
            RequireKind(metadata, JsonValueKind.Object, $"{path}.metadata");
            foreach (var entry in metadata.EnumerateObject())
            {
                if (AsText(entry.Value) is { } value)
                {
                    attributes[entry.Name] = value;
                }
            }
        }

        foreach (var name in names)
        {
            if (element.TryGetProperty(name, out var named) && AsText(named) is { } value)
            {
                attributes[name] = value;
            }
        }

        return attributes;
    }

    private static string? AsText(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.String => value.GetString(),
        _ => value.GetRawText(),
    };

    private static void RequireKind(JsonElement element, JsonValueKind kind, string path)
    {
        if (element.ValueKind != kind)
        {
            throw new FormatException($"'{path}' must be a JSON {(kind == JsonValueKind.Array ? "array" : "object")}.");
        }
    }

    private static void WriteNamed(Utf8JsonWriter writer, IReadOnlyDictionary<string, string> attributes, string name)
    {
        if (attributes.TryGetValue(name, out var value))
        {
            writer.WriteString(name, value);
        }
    }

    private static void WriteMetadata(Utf8JsonWriter writer, IReadOnlyDictionary<string, string> attributes, params ReadOnlySpan<string> named)
    {
        var started = false;
        foreach (var (name, value) in attributes)
        {
            if (named.Contains(name))
            {
                continue;
            }

            if (!started)
            {
                writer.WriteStartObject("metadata");
                started = true;
            }

            WriteValue(writer, name, value);
        }

        if (started)
        {
            writer.WriteEndObject();
        }
    }

    private static void WriteValue(Utf8JsonWriter writer, string name, string value)
    {
        if (value is "true" or "false" || JsonNumber().IsMatch(value))
        {
            writer.WritePropertyName(name);
            writer.WriteRawValue(value, skipInputValidation: true);
        }
        else
        {
            writer.WriteString(name, value);
        }
    }

    [GeneratedRegex(@"\A-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex JsonNumber();

    private static readonly IReadOnlyDictionary<string, string> EmptyAttributes = new Dictionary<string, string>(StringComparer.Ordinal);
}
