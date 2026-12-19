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

    [Theory]
    [InlineData(GraphFormat.Dot)]
    [InlineData(GraphFormat.GraphMl)]
    [InlineData(GraphFormat.Gml)]
    public void Converting_to_json_and_back_keeps_vertices_edges_attributes_and_direction(GraphFormat source)
    {
        var original = GraphReader.Read(GraphWriter.Write(GraphReader.Read(Belgium), source), source);

        var copy = GraphReader.Read(GraphWriter.Write(original, GraphFormat.Json), GraphFormat.Json);

        Assert.Equal(GraphFormat.Json, copy.Format);
        Assert.Equal(original.IsDirected, copy.IsDirected);
        Assert.Equal(original.Vertices, copy.Vertices);
        Assert.Equal(original.Edges.Select(e => (e.Source, e.Target)), copy.Edges.Select(e => (e.Source, e.Target)));
        Assert.Equal(original.Edges.Select(e => e.Attributes), copy.Edges.Select(e => e.Attributes));
        Assert.Equal(original.VertexAttributes, copy.VertexAttributes);
        Assert.Equal(original.GraphAttributes, copy.GraphAttributes);
    }

    [Fact]
    public void Undirected_graphs_keep_their_direction() =>
        Assert.False(GraphReader.Read(
            GraphWriter.Write(GraphReader.Read("graph { a -- b }"), GraphFormat.Json),
            GraphFormat.Json).IsDirected);

    [Fact]
    public void Writes_jgf_with_nodes_in_vertex_order_and_numbers_as_numbers()
    {
        var document = GraphReader.Read("""digraph { b [label="B"]; a; b -> a [weight=3, note="007", flag=true] }""");

        var json = GraphWriter.Write(document, GraphFormat.Json);

        Assert.Equal("""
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

            """.ReplaceLineEndings("\n"), json);
    }

    [Fact]
    public void Nested_metadata_and_strings_that_look_like_json_read_back_to_the_same_text()
    {
        var document = GraphReader.Read("""
            { "graph": { "nodes": { "a": { "metadata": { "pos": {"x": 1}, "n": "12", "e": "1e5", "neg": -0.5 } } } } }
            """, GraphFormat.Json);

        var copy = GraphReader.Read(GraphWriter.Write(document, GraphFormat.Json), GraphFormat.Json);

        Assert.Equal(document.VertexAttributes["a"], copy.VertexAttributes["a"]);
    }

    [Theory]
    [InlineData("g.json", "x")]
    [InlineData("G.JSON", "digraph { a -> b }")]
    [InlineData(null, """  { "graph": { "nodes": {} } }""")]
    [InlineData(null, """{ "other": [1, {"graph": 2}], "graph": {} }""")]
    [InlineData(null, """{ "graph": """)]
    public void DetectFormat_finds_json_by_extension_or_a_top_level_graph_property(string? fileName, string text) =>
        Assert.Equal(GraphFormat.Json, GraphReader.DetectFormat(text, fileName));

    [Theory]
    [InlineData("""{ "nodes": { "graph": {} } }""")]
    [InlineData("{ not json")]
    public void DetectFormat_rejects_json_without_a_top_level_graph(string text) =>
        Assert.Throws<NotSupportedException>(() => GraphReader.DetectFormat(text));

    [Fact]
    public void Read_detects_piped_json() =>
        Assert.Equal(2, GraphReader.Read("""{"graph":{"nodes":{"a":{},"b":{}}}}""").VertexCount);
}
