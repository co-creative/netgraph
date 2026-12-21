using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class EdgeListWriterTests
{
    [Test]
    public async Task Writes_source_target_and_edge_attributes_in_first_seen_order()
    {
        var document = GraphReader.Read("digraph { a -> b [weight=2]; b -> c [color=red, weight=1]; c -> a }");

        await Assert.That(GraphWriter.Write(document, GraphFormat.EdgeList)).IsEqualTo("source,target,weight,color\na,b,2,\nb,c,1,red\nc,a,,\n");
    }

    [Test]
    public async Task Quotes_cells_as_rfc_4180_requires_and_reads_them_back()
    {
        var document = GraphReader.Read("""digraph { "a,b" -> "say \"hi\"" [note="two\nlines", "x,y"=1] }""");

        var text = GraphWriter.Write(document, GraphFormat.EdgeList);
        var copy = GraphReader.ReadEdgeList(text);

        await Assert.That(text).StartsWith("source,target,note,\"x,y\"\n\"a,b\",\"say \"\"hi\"\"\",");
        await Assert.That(copy.Vertices).IsEquivalentTo(["a,b", "say \"hi\""], CollectionOrdering.Matching);
        await Assert.That(copy.Edges[0].Attributes).IsEquivalentTo(document.Edges[0].Attributes, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Edge_attributes_named_source_or_target_are_skipped()
    {
        var document = GraphReader.Read("digraph { a -> b [source=x, target=y, w=1] }");

        await Assert.That(GraphWriter.Write(document, GraphFormat.EdgeList)).IsEqualTo("source,target,w\na,b,1\n");
    }

    [Test]
    public async Task The_vertex_table_writes_every_vertex_and_its_attributes()
    {
        var document = GraphReader.Read("""graph { a [label="A, the first"]; b -- a; c [size=2, id=q] }""");

        var vertices = GraphWriter.WriteVertexTable(document);
        var copy = GraphReader.ReadEdgeList(GraphWriter.Write(document, GraphFormat.EdgeList), vertices, directed: false);

        await Assert.That(vertices).IsEqualTo("id,label,size\na,\"A, the first\",\nb,,\nc,,2\n");
        await Assert.That(copy.Vertices).IsEquivalentTo(document.Vertices, CollectionOrdering.Matching);
        await Assert.That(copy.VertexAttributes["a"]["label"]).IsEqualTo("A, the first");
        await Assert.That(copy.EdgeCount).IsEqualTo(1);
    }

    [Test]
    public async Task An_empty_graph_writes_only_the_headers()
    {
        var document = GraphReader.Read("digraph { }");

        await Assert.That(GraphWriter.Write(document, GraphFormat.EdgeList)).IsEqualTo("source,target\n");
        await Assert.That(GraphWriter.WriteVertexTable(document)).IsEqualTo("id\n");
    }

    [Test]
    [Arguments("roads.csv", "x")]
    [Arguments("ROADS.TSV", "x")]
    [Arguments(null, "source,target,weight\na,b,1\n")]
    [Arguments(null, "\"Target\"\tSource\na\tb\n")]
    public async Task DetectFormat_finds_edge_lists_by_extension_or_header(string? fileName, string text) =>
        await Assert.That(GraphReader.DetectFormat(text, fileName)).IsEqualTo(GraphFormat.EdgeList);

    [Test]
    [Arguments("from,to\na,b\n")]
    [Arguments("source;target\na;b\n")]
    public void DetectFormat_rejects_tables_without_source_and_target(string text) =>
        Assert.ThrowsExactly<NotSupportedException>(() => GraphReader.DetectFormat(text));

    [Test]
    public async Task Read_detects_an_edge_list_and_validates_the_vertex_table_writer()
    {
        await Assert.That(GraphReader.Read("source,target\na,b\n").Format).IsEqualTo(GraphFormat.EdgeList);
        Assert.ThrowsExactly<ArgumentNullException>(() => GraphWriter.WriteVertexTable(null!));
    }
}
