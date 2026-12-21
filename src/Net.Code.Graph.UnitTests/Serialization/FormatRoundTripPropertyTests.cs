using System.Text.Json.Nodes;
using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class FormatRoundTripPropertyTests
{
    /// <summary>Characters JGF and edge lists must keep exactly, including line breaks, tabs and backslashes.</summary>
    private const string FullAlphabet = "abcXYZ019 é,\"'&<>;:-_.#/{}[]=\\\t\r\n";

    /// <summary>
    /// Characters every format keeps. GraphML normalizes whitespace in values and ids, and DOT gives backslashes escape
    /// meaning, so line breaks, tabs, backslashes and leading or trailing spaces are left out for those formats.
    /// </summary>
    private const string PortableAlphabet = "abcXYZ019 é,\"'&<>;:-_.#/{}[]=";

    private static readonly string[] AttributeNames = ["label", "weight", "color", "capacity", "note"];

    private static readonly string[] SpecialValues = ["3", "2.5", "-1", "007", "1e5", "true", "null", "{}", "[1]"];

    public static List<int> Seeds() => [.. Enumerable.Range(0, 200)];

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Every_format_reads_back_the_graph_it_writes(int seed)
    {
        foreach (var format in Enum.GetValues<GraphFormat>())
        {
            var exact = format is GraphFormat.Json or GraphFormat.EdgeList;
            var original = Generate(new Random(seed), exact ? FullAlphabet : PortableAlphabet, padded: exact);
            var text = GraphWriter.Write(original, format);
            var copy = format == GraphFormat.EdgeList
                ? GraphReader.ReadEdgeList(text, GraphWriter.WriteVertexTable(original), original.IsDirected)
                : GraphReader.Read(text, format);

            var context = $"seed {seed}, {format}:\n{text}";
            await Assert.That(original.IsDirected == copy.IsDirected).IsTrue();
            await Assert.That(original.Vertices.SequenceEqual(copy.Vertices)).IsTrue();
            await Assert.That(original.Edges.Select(e => (e.Source, e.Target)).SequenceEqual(copy.Edges.Select(e => (e.Source, e.Target)))).IsTrue();
            for (var index = 0; index < original.EdgeCount; index++)
            {
                await AssertAttributes(original.Edges[index].Attributes, copy.Edges[index].Attributes, context);
            }

            foreach (var vertex in original.Vertices)
            {
                await AssertAttributes(original.VertexAttributes[vertex], copy.VertexAttributes[vertex], context);
            }

            if (format != GraphFormat.EdgeList)
            {
                await AssertAttributes(original.GraphAttributes, copy.GraphAttributes, context);
            }
        }
    }

    private static async Task AssertAttributes(IReadOnlyDictionary<string, string> expected, IReadOnlyDictionary<string, string> actual, string context) =>
        await Assert.That(expected.OrderBy(pair => pair.Key, StringComparer.Ordinal).SequenceEqual(actual.OrderBy(pair => pair.Key, StringComparer.Ordinal))).IsTrue().Because($"{context}\nexpected: {string.Join("; ", expected)}\nactual: {string.Join("; ", actual)}");

    /// <summary>Generates a graph with attributes as a JGF document, which System.Text.Json escapes correctly.</summary>
    private static GraphDocument Generate(Random random, string alphabet, bool padded)
    {
        string Text() => Generated(random, alphabet, padded);

        var vertices = Enumerable.Range(0, random.Next(0, 9))
            .Select(index => random.Next(3) == 0 ? index.ToString(System.Globalization.CultureInfo.InvariantCulture) : $"{Text()}{index}")
            .ToArray();
        var nodes = new JsonObject();
        foreach (var vertex in vertices)
        {
            nodes[vertex] = new JsonObject { ["metadata"] = Attributes(random, Text) };
        }

        var edges = new JsonArray();
        var edgeCount = vertices.Length == 0 ? 0 : random.Next(0, 13);
        for (var index = 0; index < edgeCount; index++)
        {
            edges.Add(new JsonObject
            {
                ["source"] = vertices[random.Next(vertices.Length)],
                ["target"] = vertices[random.Next(vertices.Length)],
                ["metadata"] = Attributes(random, Text),
            });
        }

        var graph = new JsonObject
        {
            ["graph"] = new JsonObject
            {
                ["directed"] = random.Next(2) == 0,
                ["metadata"] = Attributes(random, Text),
                ["nodes"] = nodes,
                ["edges"] = edges,
            },
        };
        return GraphReader.Read(graph.ToJsonString(), GraphFormat.Json);
    }

    private static JsonObject Attributes(Random random, Func<string> text)
    {
        var attributes = new JsonObject();
        foreach (var name in AttributeNames)
        {
            if (random.Next(3) == 0)
            {
                attributes[name] = random.Next(3) == 0 ? SpecialValues[random.Next(SpecialValues.Length)] : text();
            }
        }

        return attributes;
    }

    private static string Generated(Random random, string alphabet, bool padded)
    {
        var text = string.Concat(Enumerable.Range(0, random.Next(1, 8)).Select(_ => alphabet[random.Next(alphabet.Length)]));
        return padded || text.Trim() == text ? text : $"_{text}_";
    }
}
