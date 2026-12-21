using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class JsonGraphSerializerTests
{
    [Test]
    public async Task Reads_nodes_labels_metadata_and_weighted_edges()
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

        await Assert.That(document.Format).IsEqualTo(GraphFormat.Json);
        await Assert.That(document.IsDirected).IsTrue();
        await Assert.That(document.Vertices).IsEquivalentTo(["a", "b"], CollectionOrdering.Matching);
        await Assert.That(document.VertexAttributes["a"]["label"]).IsEqualTo("Antwerp");
        await Assert.That(document.VertexAttributes["a"]["population"]).IsEqualTo("530000");
        await Assert.That(document.VertexAttributes["a"]["capital"]).IsEqualTo("false");
        await Assert.That(document.VertexAttributes["b"]).IsEmpty();
        var edge = await Assert.That(document.Edges).HasSingleItem();
        await Assert.That((edge.Source, edge.Target)).IsEqualTo(("a", "b"));
        await Assert.That(edge.Attributes["weight"]).IsEqualTo("3");
        await Assert.That(edge.Attributes["relation"]).IsEqualTo("road");
        await Assert.That(document.InferWeightAttribute()).IsEqualTo("weight");
        await Assert.That(document.GraphAttributes["label"]).IsEqualTo("Roads");
        await Assert.That(document.GraphAttributes["region"]).IsEqualTo("Flanders");
    }

    [Test]
    [Arguments("false", false)]
    [Arguments("true", true)]
    public async Task Directed_selects_the_graph_kind(string directed, bool expected)
    {
        var document = GraphReader.Read(
            $$"""{ "graph": { "directed": {{directed}}, "nodes": { "a": {}, "b": {} }, "edges": [ { "source": "a", "target": "b" } ] } }""",
            GraphFormat.Json);

        await Assert.That(document.IsDirected).IsEqualTo(expected);
        await Assert.That(document.EdgeCount).IsEqualTo(1);
    }

    [Test]
    public async Task Directed_defaults_to_true() =>
        await Assert.That(GraphReader.Read("""{ "graph": { "nodes": { "a": {} } } }""", GraphFormat.Json).IsDirected).IsTrue();

    [Test]
    public async Task Nested_metadata_is_kept_as_json_text_and_null_is_left_out()
    {
        var document = GraphReader.Read("""
            { "graph": { "nodes": { "a": { "metadata": { "tags": ["x", "y"], "pos": {"x": 1}, "gone": null } } } } }
            """, GraphFormat.Json);

        var attributes = document.VertexAttributes["a"];
        await Assert.That(attributes["tags"]).IsEqualTo("""["x", "y"]""");
        await Assert.That(attributes["pos"]).IsEqualTo("""{"x": 1}""");
        await Assert.That(attributes.ContainsKey("gone")).IsFalse();
    }

    [Test]
    public async Task Node_label_wins_over_a_metadata_label()
    {
        var document = GraphReader.Read(
            """{ "graph": { "nodes": { "a": { "label": "top", "metadata": { "label": "inner" } } } } }""",
            GraphFormat.Json);

        await Assert.That(document.VertexAttributes["a"]["label"]).IsEqualTo("top");
    }

    [Test]
    public async Task Edge_ids_and_labels_become_attributes()
    {
        var document = GraphReader.Read("""
            { "graph": { "id": "g1", "nodes": { "a": {}, "b": {} },
              "edges": [ { "id": "e1", "source": "a", "target": "b", "label": "ab" } ] } }
            """, GraphFormat.Json);

        await Assert.That(document.GraphAttributes["id"]).IsEqualTo("g1");
        await Assert.That(document.Edges[0].Attributes["id"]).IsEqualTo("e1");
        await Assert.That(document.Edges[0].Attributes["label"]).IsEqualTo("ab");
    }

    [Test]
    public async Task An_edge_to_a_missing_node_names_the_edge_index_and_the_node()
    {
        var exception = Assert.ThrowsExactly<FormatException>(() => GraphReader.Read("""
            { "graph": { "nodes": { "a": {}, "b": {} },
              "edges": [ { "source": "a", "target": "b" }, { "source": "b", "target": "c" } ] } }
            """, GraphFormat.Json));

        await Assert.That(exception.Message).Contains("edges[1]");
        await Assert.That(exception.Message).Contains("'c'");
    }

    [Test]
    [Arguments("""{ "graph": """)]
    [Arguments("""[1, 2]""")]
    [Arguments("""{ "nodes": {} }""")]
    [Arguments("""{ "graphs": [ { "nodes": {} } ] }""")]
    [Arguments("""{ "graph": [] }""")]
    [Arguments("""{ "graph": { "nodes": [ { "id": "a" } ] } }""")]
    [Arguments("""{ "graph": { "nodes": { "a": 1 } } }""")]
    [Arguments("""{ "graph": { "nodes": { "a": { "metadata": [] } } } }""")]
    [Arguments("""{ "graph": { "nodes": { "a": {} }, "edges": {} } }""")]
    [Arguments("""{ "graph": { "nodes": { "a": {} }, "edges": [ { "target": "a" } ] } }""")]
    [Arguments("""{ "graph": { "nodes": { "a": {} }, "edges": [ { "source": 1, "target": "a" } ] } }""")]
    [Arguments("""{ "graph": { "directed": "yes" } }""")]
    [Arguments("""{ "graph": { "hyperedges": [ { "nodes": ["a"] } ] } }""")]
    public void Invalid_documents_throw_FormatException(string text) =>
        Assert.ThrowsExactly<FormatException>(() => GraphReader.Read(text, GraphFormat.Json));
}
