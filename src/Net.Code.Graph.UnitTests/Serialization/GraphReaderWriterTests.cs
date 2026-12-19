using Net.Code.Graph.Serialization;
using Net.Code.Graph.Serialization.Gml;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class GraphReaderWriterTests
{
    [Fact]
    public void Dot_subgraphs_contribute_vertices_and_act_as_edge_endpoints()
    {
        var document = GraphReader.Read("""
            digraph G {
              subgraph cluster_a { a1; a2; }
              start -> { a1 a2 } -> end;
              subgraph { x -> y }
            }
            """);

        Assert.True(document.IsDirected);
        Assert.Equal(["a1", "a2", "start", "end", "x", "y"], document.Vertices);
        Assert.Equal(
            [("start", "a1"), ("start", "a2"), ("a1", "end"), ("a2", "end"), ("x", "y")],
            document.Edges.Select(e => (e.Source, e.Target)));
    }

    [Fact]
    public void Dot_default_attributes_apply_to_later_elements_within_their_scope()
    {
        var document = GraphReader.Read("""
            graph {
              node [shape=box]; edge [color=red]
              a -- b [color=blue]
              subgraph { node [shape=circle]; c -- d }
              e
            }
            """, GraphFormat.Dot);

        Assert.Equal("box", document.VertexAttributes["a"]["shape"]);
        Assert.Equal("circle", document.VertexAttributes["c"]["shape"]);
        Assert.Equal("box", document.VertexAttributes["e"]["shape"]);
        Assert.Equal("blue", document.Edges[0].Attributes["color"]);
        Assert.Equal("red", document.Edges[1].Attributes["color"]);
    }

    [Fact]
    public void Dot_strict_graphs_merge_parallel_edges()
    {
        var document = GraphReader.Read("strict graph { a -- b [w=1]; b -- a [label=x]; a -- c }");

        Assert.Equal(2, document.EdgeCount);
        Assert.Equal("1", document.Edges[0].Attributes["w"]);
        Assert.Equal("x", document.Edges[0].Attributes["label"]);
    }

    [Fact]
    public void Dot_reads_html_ids_concatenation_escapes_ports_and_graph_attributes()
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

        Assert.Equal("LR", document.GraphAttributes["rankdir"]);
        Assert.Equal("top", document.GraphAttributes["label"]);
        Assert.Equal("<b>bold</b>", document.VertexAttributes["a"]["label"]);
        Assert.Equal("say \"hi\" there\\n", document.VertexAttributes["b"]["label"]);
        Assert.Equal(["a", "b"], document.Vertices);
        Assert.Equal(("a", "b"), (document.Edges[0].Source, document.Edges[0].Target));
    }

    [Theory]
    [InlineData("digraph { a -- b }")]
    [InlineData("graph { a -> b }")]
    [InlineData("digraph { a -> b")]
    [InlineData("digraph { a [label=\"x] }")]
    [InlineData("flowchart { a }")]
    public void Invalid_dot_throws_FormatException(string text) =>
        Assert.Throws<FormatException>(() => GraphReader.Read(text, GraphFormat.Dot));

    [Fact]
    public void GraphMl_attributes_are_named_by_attribute_name_not_key_id()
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

        Assert.Equal(GraphFormat.GraphMl, document.Format);
        Assert.Equal("Alpha", document.VertexAttributes["a"]["name"]);
        Assert.True(document.Edges[0].TryGetNumber("weight", out var weight));
        Assert.Equal(2.5, weight);
        Assert.Equal(GraphDocument.WeightAttribute, document.InferWeightAttribute());
        Assert.Equal(2, document.DataKeys.Count);
    }

    [Theory]
    [InlineData(GraphFormat.GraphMl)]
    [InlineData(GraphFormat.Dot)]
    [InlineData(GraphFormat.Gml)]
    public void Writing_and_reading_back_keeps_vertices_edges_and_attributes(GraphFormat format)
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

        Assert.Equal(format, copy.Format);
        Assert.False(copy.IsDirected);
        Assert.Equal(original.Vertices, copy.Vertices);
        Assert.Equal(original.Edges.Select(e => (e.Source, e.Target)), copy.Edges.Select(e => (e.Source, e.Target)));
        Assert.Equal("45", copy.Edges[0].Attributes["weight"]);
        Assert.Equal("97.5", copy.Edges[1].Attributes["weight"]);
        Assert.Equal("530000", copy.VertexAttributes["Antwerp"]["population"]);
        Assert.Equal("Wallonia \"south\"", copy.VertexAttributes["Liège"]["region"]);
        Assert.Equal("Belgium & co", copy.GraphAttributes["label"]);
    }

    [Fact]
    public void Gml_writer_writes_integers_as_numbers_and_escapes_strings()
    {
        var graph = Graph.CreateDirected<int>([(1, 2)]);

        var gml = GmlSerializer.WriteDirected(
            graph,
            v => v.ToString(System.Globalization.CultureInfo.InvariantCulture),
            new GmlWriteOptions<int, Edge<int>>
            {
                VertexAttributesSelector = v => new Dictionary<string, string> { ["label"] = v == 1 ? "\"é\"" : "two" },
            });

        Assert.Contains("    id 1", gml, StringComparison.Ordinal);
        Assert.Contains("label \"&quot;&#233;&quot;\"", gml, StringComparison.Ordinal);
        Assert.Contains("directed 1", gml, StringComparison.Ordinal);
        var back = GraphReader.Read(gml, GraphFormat.Gml);
        Assert.Equal("\"é\"", back.VertexAttributes["1"]["label"]);
    }

    [Fact]
    public void Gml_writer_rejects_invalid_attribute_names()
    {
        var graph = Graph.CreateUndirected<string>([("a", "b")]);

        Assert.Throws<ArgumentException>(() => GmlSerializer.WriteUndirected(
            graph,
            v => v,
            new GmlWriteOptions<string, Edge<string>> { EdgeAttributesSelector = _ => new Dictionary<string, string> { ["bad name"] = "1" } }));
    }

    [Fact]
    public void Writers_use_the_graph_vertex_comparer()
    {
        var graph = Graph.CreateUndirected<string>([("a", "B"), ("b", "c")], StringComparer.OrdinalIgnoreCase);

        var gml = GmlSerializer.WriteUndirected(graph, v => v);

        Assert.Equal(3, GraphReader.Read(gml, GraphFormat.Gml).VertexCount);
    }

    [Theory]
    [InlineData("g.graphml", "x", GraphFormat.GraphMl)]
    [InlineData("g.gv", "x", GraphFormat.Dot)]
    [InlineData("g.GML", "x", GraphFormat.Gml)]
    [InlineData(null, "  <graphml/>", GraphFormat.GraphMl)]
    [InlineData(null, "graph [ node [ id 1 ] ]", GraphFormat.Gml)]
    [InlineData(null, "strict digraph { a -> b }", GraphFormat.Dot)]
    [InlineData(null, "// Roads.\n/* Two towns. */\ngraph { a -- b }", GraphFormat.Dot)]
    public void DetectFormat_uses_the_extension_then_the_text(string? fileName, string text, GraphFormat expected) =>
        Assert.Equal(expected, GraphReader.DetectFormat(text, fileName));

    [Fact]
    public void Reader_and_writer_validate_arguments()
    {
        Assert.Throws<ArgumentNullException>(() => GraphReader.Read(null!));
        Assert.Throws<NotSupportedException>(() => GraphReader.Read("hello"));
        Assert.Throws<ArgumentNullException>(() => GraphWriter.Write(null!, GraphFormat.Dot));
        Assert.Throws<ArgumentOutOfRangeException>(() => GraphReader.Read("graph {}", (GraphFormat)42));
        Assert.Throws<ArgumentNullException>(() => new AttributedEdge("a", null!));
    }
}
