using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class JsonGraphRoundTripTests
{
    private const string Belgium = """
        digraph {
          label="Belgium & co"
          Antwerp [population=530000, label="Antwerpen"]
          "Liège" [region="Wallonia \"south\""]
          Antwerp -> Brussels [weight=45, label="E19"]
          Brussels -> "Liège" [weight=97.5, id=e2]
          Brussels -> Brussels
          Ghent
        }
        """;

    [Test]
    [Arguments(GraphFormat.Dot)]
    [Arguments(GraphFormat.GraphMl)]
    [Arguments(GraphFormat.Gml)]
    public async Task Converting_to_json_and_back_keeps_vertices_edges_attributes_and_direction(GraphFormat source)
    {
        var original = GraphReader.Read(GraphWriter.Write(GraphReader.Read(Belgium), source), source);

        var copy = GraphReader.Read(GraphWriter.Write(original, GraphFormat.Json), GraphFormat.Json);

        await Assert.That(copy.Format).IsEqualTo(GraphFormat.Json);
        await Assert.That(copy.IsDirected).IsEqualTo(original.IsDirected);
        await Assert.That(copy.Vertices).IsEquivalentTo(original.Vertices, CollectionOrdering.Matching);
        await Assert.That(copy.Edges.Select(e => (e.Source, e.Target))).IsEquivalentTo(original.Edges.Select(e => (e.Source, e.Target)), CollectionOrdering.Matching);
        await SequenceAssert.AreEqual(original.Edges.Select(e => e.Attributes), copy.Edges.Select(e => e.Attributes));
        await SequenceAssert.AreEqual(original.VertexAttributes, copy.VertexAttributes);
        await SequenceAssert.AreEqual(original.GraphAttributes, copy.GraphAttributes);
    }

    [Test]
    public async Task Undirected_graphs_keep_their_direction() =>
        await Assert.That(GraphReader.Read(
            GraphWriter.Write(GraphReader.Read("graph { a -- b }"), GraphFormat.Json),
            GraphFormat.Json).IsDirected).IsFalse();

    [Test]
    public async Task Writes_jgf_with_nodes_in_vertex_order_and_numbers_as_numbers()
    {
        var document = GraphReader.Read("""digraph { b [label="B"]; a; b -> a [weight=3, note="007", flag=true] }""");

        var json = GraphWriter.Write(document, GraphFormat.Json);

        await Assert.That(json).IsEqualTo("""
            {
              "graph": {
                "directed": true,
                "nodes": {
                  "b": {
                    "label": "B"
                  },
                  "a": {}
                },
                "edges": [
                  {
                    "source": "b",
                    "target": "a",
                    "metadata": {
                      "weight": 3,
                      "note": "007",
                      "flag": true
                    }
                  }
                ]
              }
            }

            """.ReplaceLineEndings("\n"));
    }

    [Test]
    public async Task Nested_metadata_and_strings_that_look_like_json_read_back_to_the_same_text()
    {
        var document = GraphReader.Read("""
            { "graph": { "nodes": { "a": { "metadata": { "pos": {"x": 1}, "n": "12", "e": "1e5", "neg": -0.5 } } } } }
            """, GraphFormat.Json);

        var copy = GraphReader.Read(GraphWriter.Write(document, GraphFormat.Json), GraphFormat.Json);

        await Assert.That(copy.VertexAttributes["a"]).IsEquivalentTo(document.VertexAttributes["a"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("g.json", "x")]
    [Arguments("G.JSON", "digraph { a -> b }")]
    [Arguments(null, """  { "graph": { "nodes": {} } }""")]
    [Arguments(null, """{ "other": [1, {"graph": 2}], "graph": {} }""")]
    [Arguments(null, """{ "graph": """)]
    public async Task DetectFormat_finds_json_by_extension_or_a_top_level_graph_property(string? fileName, string text) =>
        await Assert.That(GraphReader.DetectFormat(text, fileName)).IsEqualTo(GraphFormat.Json);

    [Test]
    [Arguments("""{ "nodes": { "graph": {} } }""")]
    [Arguments("{ not json")]
    public void DetectFormat_rejects_json_without_a_top_level_graph(string text) =>
        Assert.ThrowsExactly<NotSupportedException>(() => GraphReader.DetectFormat(text));

    [Test]
    public async Task Read_detects_piped_json() =>
        await Assert.That(GraphReader.Read("""{"graph":{"nodes":{"a":{},"b":{}}}}""").VertexCount).IsEqualTo(2);
}
