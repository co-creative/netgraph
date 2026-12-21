using Net.Code.Graph.Serialization;
using Net.Code.Graph.Serialization.Gml;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class GraphReaderWriterTests
{
    [Test]
    public async Task Dot_subgraphs_contribute_vertices_and_act_as_edge_endpoints()
    {
        var document = GraphReader.Read("""
            digraph G {
              subgraph cluster_a { a1; a2; }
              start -> { a1 a2 } -> end;
              subgraph { x -> y }
            }
            """);

        await Assert.That(document.IsDirected).IsTrue();
        await Assert.That(document.Vertices).IsEquivalentTo(["a1", "a2", "start", "end", "x", "y"], CollectionOrdering.Matching);
        await Assert.That(document.Edges.Select(e => (e.Source, e.Target))).IsEquivalentTo([("start", "a1"), ("start", "a2"), ("a1", "end"), ("a2", "end"), ("x", "y")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Dot_default_attributes_apply_to_later_elements_within_their_scope()
    {
        var document = GraphReader.Read("""
            graph {
              node [shape=box]; edge [color=red]
              a -- b [color=blue]
              subgraph { node [shape=circle]; c -- d }
              e
            }
            """, GraphFormat.Dot);

        await Assert.That(document.VertexAttributes["a"]["shape"]).IsEqualTo("box");
        await Assert.That(document.VertexAttributes["c"]["shape"]).IsEqualTo("circle");
        await Assert.That(document.VertexAttributes["e"]["shape"]).IsEqualTo("box");
        await Assert.That(document.Edges[0].Attributes["color"]).IsEqualTo("blue");
        await Assert.That(document.Edges[1].Attributes["color"]).IsEqualTo("red");
    }

    [Test]
    public async Task Dot_strict_graphs_merge_parallel_edges()
    {
        var document = GraphReader.Read("strict graph { a -- b [w=1]; b -- a [label=x]; a -- c }");

        await Assert.That(document.EdgeCount).IsEqualTo(2);
        await Assert.That(document.Edges[0].Attributes["w"]).IsEqualTo("1");
        await Assert.That(document.Edges[0].Attributes["label"]).IsEqualTo("x");
    }

    [Test]
    public async Task Dot_reads_html_ids_concatenation_escapes_ports_and_graph_attributes()
    {
        var document = GraphReader.Read("""
            digraph "my graph" {
              rankdir = LR
              graph [label="top"]
              a [label=<<b>bold</b>>]
              b [label="say \"hi\"" + " there\n"]
              a:port1:n -> b:s
            }
            """);

        await Assert.That(document.GraphAttributes["rankdir"]).IsEqualTo("LR");
        await Assert.That(document.GraphAttributes["label"]).IsEqualTo("top");
        await Assert.That(document.VertexAttributes["a"]["label"]).IsEqualTo("<b>bold</b>");
        await Assert.That(document.VertexAttributes["b"]["label"]).IsEqualTo("say \"hi\" there\\n");
        await Assert.That(document.Vertices).IsEquivalentTo(["a", "b"], CollectionOrdering.Matching);
        await Assert.That((document.Edges[0].Source, document.Edges[0].Target)).IsEqualTo(("a", "b"));
    }

    [Test]
    [Arguments("digraph { a -- b }")]
    [Arguments("graph { a -> b }")]
    [Arguments("digraph { a -> b")]
    [Arguments("digraph { a [label=\"x] }")]
    [Arguments("flowchart { a }")]
    public void Invalid_dot_throws_FormatException(string text) =>
        Assert.ThrowsExactly<FormatException>(() => GraphReader.Read(text, GraphFormat.Dot));

    [Test]
    public async Task GraphMl_attributes_are_named_by_attribute_name_not_key_id()
    {
        var document = GraphReader.Read("""
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <key id="d0" for="edge" attr.name="weight" attr.type="double"/>
              <key id="d1" for="node" attr.name="name" attr.type="string"/>
              <graph edgedefault="directed">
                <node id="a"><data key="d1">Alpha</data></node>
                <node id="b"/>
                <edge source="a" target="b"><data key="d0">2.5</data></edge>
              </graph>
            </graphml>
            """);

        await Assert.That(document.Format).IsEqualTo(GraphFormat.GraphMl);
        await Assert.That(document.VertexAttributes["a"]["name"]).IsEqualTo("Alpha");
        await Assert.That(document.Edges[0].TryGetNumber("weight", out var weight)).IsTrue();
        await Assert.That(weight).IsEqualTo(2.5);
        await Assert.That(document.InferWeightAttribute()).IsEqualTo(GraphDocument.WeightAttribute);
        await Assert.That(document.DataKeys.Count).IsEqualTo(2);
    }

    [Test]
    [Arguments(GraphFormat.GraphMl)]
    [Arguments(GraphFormat.Dot)]
    [Arguments(GraphFormat.Gml)]
    public async Task Writing_and_reading_back_keeps_vertices_edges_and_attributes(GraphFormat format)
    {
        var original = GraphReader.Read("""
            graph {
              label="Belgium & co"
              Antwerp [population=530000]
              "Liège" [region="Wallonia \"south\""]
              Antwerp -- Brussels [weight=45]
              Brussels -- "Liège" [weight=97.5]
              Brussels -- Brussels
              Ghent
            }
            """);

        var text = GraphWriter.Write(original, format);
        var copy = GraphReader.Read(text, format);

        await Assert.That(copy.Format).IsEqualTo(format);
        await Assert.That(copy.IsDirected).IsFalse();
        await Assert.That(copy.Vertices).IsEquivalentTo(original.Vertices, CollectionOrdering.Matching);
        await Assert.That(copy.Edges.Select(e => (e.Source, e.Target))).IsEquivalentTo(original.Edges.Select(e => (e.Source, e.Target)), CollectionOrdering.Matching);
        await Assert.That(copy.Edges[0].Attributes["weight"]).IsEqualTo("45");
        await Assert.That(copy.Edges[1].Attributes["weight"]).IsEqualTo("97.5");
        await Assert.That(copy.VertexAttributes["Antwerp"]["population"]).IsEqualTo("530000");
        await Assert.That(copy.VertexAttributes["Liège"]["region"]).IsEqualTo("Wallonia \"south\"");
        await Assert.That(copy.GraphAttributes["label"]).IsEqualTo("Belgium & co");
    }

    [Test]
    public async Task Gml_writer_writes_integers_as_numbers_and_escapes_strings()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);

        var gml = GmlSerializer.WriteDirected(
            graph,
            v => v.ToString(System.Globalization.CultureInfo.InvariantCulture),
            new GmlWriteOptions<int, Edge<int>>
            {
                VertexAttributesSelector = v => new Dictionary<string, string> { ["label"] = v == 1 ? "\"é\"" : "two" },
            });

        await Assert.That(gml).Contains("    id 1");
        await Assert.That(gml).Contains("label \"&quot;&#233;&quot;\"");
        await Assert.That(gml).Contains("directed 1");
        var back = GraphReader.Read(gml, GraphFormat.Gml);
        await Assert.That(back.VertexAttributes["1"]["label"]).IsEqualTo("\"é\"");
    }

    [Test]
    public void Gml_writer_rejects_invalid_attribute_names()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);

        Assert.ThrowsExactly<ArgumentException>(() => GmlSerializer.WriteUndirected(
            graph,
            v => v,
            new GmlWriteOptions<string, Edge<string>> { EdgeAttributesSelector = _ => new Dictionary<string, string> { ["bad name"] = "1" } }));
    }

    [Test]
    public async Task Writers_use_the_graph_vertex_comparer()
    {
        var graph = Graph.CreateUndirected<string>([("a", "B"), ("b", "c")], StringComparer.OrdinalIgnoreCase);

        var gml = GmlSerializer.WriteUndirected(graph, v => v);

        await Assert.That(GraphReader.Read(gml, GraphFormat.Gml).VertexCount).IsEqualTo(3);
    }

    [Test]
    [Arguments("g.graphml", "x", GraphFormat.GraphMl)]
    [Arguments("g.gv", "x", GraphFormat.Dot)]
    [Arguments("g.GML", "x", GraphFormat.Gml)]
    [Arguments(null, "  <graphml/>", GraphFormat.GraphMl)]
    [Arguments(null, "graph [ node [ id 1 ] ]", GraphFormat.Gml)]
    [Arguments(null, "strict digraph { a -> b }", GraphFormat.Dot)]
    [Arguments(null, "// Roads.\n/* Two towns. */\ngraph { a -- b }", GraphFormat.Dot)]
    public async Task DetectFormat_uses_the_extension_then_the_text(string? fileName, string text, GraphFormat expected) =>
        await Assert.That(GraphReader.DetectFormat(text, fileName)).IsEqualTo(expected);

    [Test]
    public void Reader_and_writer_validate_arguments()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GraphReader.Read(null!));
        Assert.ThrowsExactly<NotSupportedException>(() => GraphReader.Read("hello"));
        Assert.ThrowsExactly<ArgumentNullException>(() => GraphWriter.Write(null!, GraphFormat.Dot));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GraphReader.Read("graph {}", (GraphFormat)42));
        Assert.ThrowsExactly<ArgumentNullException>(() => new AttributedEdge("a", null!));
    }
}
