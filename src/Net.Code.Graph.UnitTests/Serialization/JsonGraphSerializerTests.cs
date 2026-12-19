using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class JsonGraphSerializerTests
{
    [Fact]
    public void Reads_nodes_labels_metadata_and_weighted_edges()
    {
        var document = GraphReader.Read("""
            {
              "graph": {
                "label": "Roads",
                "metadata": { "region": "Flanders" },
                "nodes": {
                  "a": { "label": "Antwerp", "metadata": { "population": 530000, "capital": false } },
                  "b": {}
                },
                "edges": [
                  { "source": "a", "target": "b", "relation": "road", "metadata": { "weight": 3 } }
                ]
              }
            }
            """, GraphFormat.Json);

        Assert.Equal(GraphFormat.Json, document.Format);
        Assert.True(document.IsDirected);
        Assert.Equal(["a", "b"], document.Vertices);
        Assert.Equal("Antwerp", document.VertexAttributes["a"]["label"]);
        Assert.Equal("530000", document.VertexAttributes["a"]["population"]);
        Assert.Equal("false", document.VertexAttributes["a"]["capital"]);
        Assert.Empty(document.VertexAttributes["b"]);
        var edge = Assert.Single(document.Edges);
        Assert.Equal(("a", "b"), (edge.Source, edge.Target));
        Assert.Equal("3", edge.Attributes["weight"]);
        Assert.Equal("road", edge.Attributes["relation"]);
        Assert.Equal("weight", document.InferWeightAttribute());
        Assert.Equal("Roads", document.GraphAttributes["label"]);
        Assert.Equal("Flanders", document.GraphAttributes["region"]);
    }

    [Theory]
    [InlineData("false", false)]
    [InlineData("true", true)]
    public void Directed_selects_the_graph_kind(string directed, bool expected)
    {
        var document = GraphReader.Read(
            $$"""{ "graph": { "directed": {{directed}}, "nodes": { "a": {}, "b": {} }, "edges": [ { "source": "a", "target": "b" } ] } }""",
            GraphFormat.Json);

        Assert.Equal(expected, document.IsDirected);
        Assert.Equal(1, document.EdgeCount);
    }

    [Fact]
    public void Directed_defaults_to_true() =>
        Assert.True(GraphReader.Read("""{ "graph": { "nodes": { "a": {} } } }""", GraphFormat.Json).IsDirected);

    [Fact]
    public void Nested_metadata_is_kept_as_json_text_and_null_is_left_out()
    {
        var document = GraphReader.Read("""
            { "graph": { "nodes": { "a": { "metadata": { "tags": ["x", "y"], "pos": {"x": 1}, "gone": null } } } } }
            """, GraphFormat.Json);

        var attributes = document.VertexAttributes["a"];
        Assert.Equal("""["x", "y"]""", attributes["tags"]);
        Assert.Equal("""{"x": 1}""", attributes["pos"]);
        Assert.False(attributes.ContainsKey("gone"));
    }

    [Fact]
    public void Node_label_wins_over_a_metadata_label()
    {
        var document = GraphReader.Read(
            """{ "graph": { "nodes": { "a": { "label": "top", "metadata": { "label": "inner" } } } } }""",
            GraphFormat.Json);

        Assert.Equal("top", document.VertexAttributes["a"]["label"]);
    }

    [Fact]
    public void Edge_ids_and_labels_become_attributes()
    {
        var document = GraphReader.Read("""
            { "graph": { "id": "g1", "nodes": { "a": {}, "b": {} },
              "edges": [ { "id": "e1", "source": "a", "target": "b", "label": "ab" } ] } }
            """, GraphFormat.Json);

        Assert.Equal("g1", document.GraphAttributes["id"]);
        Assert.Equal("e1", document.Edges[0].Attributes["id"]);
        Assert.Equal("ab", document.Edges[0].Attributes["label"]);
    }

    [Fact]
    public void An_edge_to_a_missing_node_names_the_edge_index_and_the_node()
    {
        var exception = Assert.Throws<FormatException>(() => GraphReader.Read("""
            { "graph": { "nodes": { "a": {}, "b": {} },
              "edges": [ { "source": "a", "target": "b" }, { "source": "b", "target": "c" } ] } }
            """, GraphFormat.Json));

        Assert.Contains("edges[1]", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'c'", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "graph": """)]
    [InlineData("""[1, 2]""")]
    [InlineData("""{ "nodes": {} }""")]
    [InlineData("""{ "graphs": [ { "nodes": {} } ] }""")]
    [InlineData("""{ "graph": [] }""")]
    [InlineData("""{ "graph": { "nodes": [ { "id": "a" } ] } }""")]
    [InlineData("""{ "graph": { "nodes": { "a": 1 } } }""")]
    [InlineData("""{ "graph": { "nodes": { "a": { "metadata": [] } } } }""")]
    [InlineData("""{ "graph": { "nodes": { "a": {} }, "edges": {} } }""")]
    [InlineData("""{ "graph": { "nodes": { "a": {} }, "edges": [ { "target": "a" } ] } }""")]
    [InlineData("""{ "graph": { "nodes": { "a": {} }, "edges": [ { "source": 1, "target": "a" } ] } }""")]
    [InlineData("""{ "graph": { "directed": "yes" } }""")]
    [InlineData("""{ "graph": { "hyperedges": [ { "nodes": ["a"] } ] } }""")]
    public void Invalid_documents_throw_FormatException(string text) =>
        Assert.Throws<FormatException>(() => GraphReader.Read(text, GraphFormat.Json));
}
