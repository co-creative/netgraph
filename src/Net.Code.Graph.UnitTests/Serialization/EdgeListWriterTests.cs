using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class EdgeListWriterTests
{
    [Fact]
    public void Writes_source_target_and_edge_attributes_in_first_seen_order()
    {
        var document = GraphReader.Read("digraph { a -> b [weight=2]; b -> c [color=red, weight=1]; c -> a }");

        Assert.Equal("source,target,weight,color\na,b,2,\nb,c,1,red\nc,a,,\n", GraphWriter.Write(document, GraphFormat.EdgeList));
    }

    [Fact]
    public void Quotes_cells_as_rfc_4180_requires_and_reads_them_back()
    {
        var document = GraphReader.Read("""digraph { "a,b" -> "say \"hi\"" [note="two\nlines", "x,y"=1] }""");

        var text = GraphWriter.Write(document, GraphFormat.EdgeList);
        var copy = GraphReader.ReadEdgeList(text);

        Assert.StartsWith("source,target,note,\"x,y\"\n\"a,b\",\"say \"\"hi\"\"\",", text, StringComparison.Ordinal);
        Assert.Equal(["a,b", "say \"hi\""], copy.Vertices);
        Assert.Equal(document.Edges[0].Attributes, copy.Edges[0].Attributes);
    }

    [Fact]
    public void Edge_attributes_named_source_or_target_are_skipped()
    {
        var document = GraphReader.Read("digraph { a -> b [source=x, target=y, w=1] }");

        Assert.Equal("source,target,w\na,b,1\n", GraphWriter.Write(document, GraphFormat.EdgeList));
    }

    [Fact]
    public void The_vertex_table_writes_every_vertex_and_its_attributes()
    {
        var document = GraphReader.Read("""graph { a [label="A, the first"]; b -- a; c [size=2, id=q] }""");

        var vertices = GraphWriter.WriteVertexTable(document);
        var copy = GraphReader.ReadEdgeList(GraphWriter.Write(document, GraphFormat.EdgeList), vertices, directed: false);

        Assert.Equal("id,label,size\na,\"A, the first\",\nb,,\nc,,2\n", vertices);
        Assert.Equal(document.Vertices, copy.Vertices);
        Assert.Equal("A, the first", copy.VertexAttributes["a"]["label"]);
        Assert.Equal(1, copy.EdgeCount);
    }

    [Fact]
    public void An_empty_graph_writes_only_the_headers()
    {
        var document = GraphReader.Read("digraph { }");

        Assert.Equal("source,target\n", GraphWriter.Write(document, GraphFormat.EdgeList));
        Assert.Equal("id\n", GraphWriter.WriteVertexTable(document));
    }

    [Theory]
    [InlineData("roads.csv", "x")]
    [InlineData("ROADS.TSV", "x")]
    [InlineData(null, "source,target,weight\na,b,1\n")]
    [InlineData(null, "\"Target\"\tSource\na\tb\n")]
    public void DetectFormat_finds_edge_lists_by_extension_or_header(string? fileName, string text) =>
        Assert.Equal(GraphFormat.EdgeList, GraphReader.DetectFormat(text, fileName));

    [Theory]
    [InlineData("from,to\na,b\n")]
    [InlineData("source;target\na;b\n")]
    public void DetectFormat_rejects_tables_without_source_and_target(string text) =>
        Assert.Throws<NotSupportedException>(() => GraphReader.DetectFormat(text));

    [Fact]
    public void Read_detects_an_edge_list_and_validates_the_vertex_table_writer()
    {
        Assert.Equal(GraphFormat.EdgeList, GraphReader.Read("source,target\na,b\n").Format);
        Assert.Throws<ArgumentNullException>(() => GraphWriter.WriteVertexTable(null!));
    }
}
