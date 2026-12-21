using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class EdgeListReaderTests
{
    [Test]
    public async Task Reads_capacities_from_a_spreadsheet_export()
    {
        var document = GraphReader.Read("source,target,capacity\ns,a,4\na,t,\"2\"\n", GraphFormat.EdgeList);

        await Assert.That(document.Format).IsEqualTo(GraphFormat.EdgeList);
        await Assert.That(document.IsDirected).IsTrue();
        await Assert.That(document.Vertices).IsEquivalentTo(["s", "a", "t"], CollectionOrdering.Matching);
        await Assert.That(document.Edges.Select(e => (e.Source, e.Target))).IsEquivalentTo([("s", "a"), ("a", "t")], CollectionOrdering.Matching);
        await Assert.That(document.Edges.Select(e => e.Attributes["capacity"])).IsEquivalentTo(["4", "2"], CollectionOrdering.Matching);
        await Assert.That(document.GraphAttributes).IsEmpty();
        foreach (var item in document.VertexAttributes.Values)
        {
            await Assert.That(item).IsEmpty();
        }
    }

    [Test]
    public async Task Source_and_target_columns_may_come_anywhere_and_in_any_case()
    {
        var document = GraphReader.ReadEdgeList("weight,Target,SOURCE\n2.5,b,a");

        var edge = await Assert.That(document.Edges).HasSingleItem();
        await Assert.That((edge.Source, edge.Target)).IsEqualTo(("a", "b"));
        await Assert.That(edge.Attributes["weight"]).IsEqualTo("2.5");
        await Assert.That(document.InferWeightAttribute()).IsEqualTo("weight");
    }

    [Test]
    public async Task Quoted_cells_hold_delimiters_quotes_and_line_breaks()
    {
        var document = GraphReader.ReadEdgeList("source,target,note\r\n\"a,b\",\"say \"\"hi\"\"\",\"two\r\nlines\"\r\n");

        var edge = await Assert.That(document.Edges).HasSingleItem();
        await Assert.That(edge.Source).IsEqualTo("a,b");
        await Assert.That(edge.Target).IsEqualTo("say \"hi\"");
        await Assert.That(edge.Attributes["note"]).IsEqualTo("two\r\nlines");
    }

    [Test]
    public async Task Tab_separated_when_the_header_has_a_tab_and_no_comma()
    {
        var document = GraphReader.ReadEdgeList("source\ttarget\tlabel\na\tb\tx,y\n");

        var edge = await Assert.That(document.Edges).HasSingleItem();
        await Assert.That((edge.Source, edge.Target)).IsEqualTo(("a", "b"));
        await Assert.That(edge.Attributes["label"]).IsEqualTo("x,y");
    }

    [Test]
    public async Task The_delimiter_comes_from_the_header_after_leading_blank_lines()
    {
        var document = GraphReader.ReadEdgeList("\n\r\nsource\ttarget\na\tb\n");

        await Assert.That((document.Edges[0].Source, document.Edges[0].Target)).IsEqualTo(("a", "b"));
        await Assert.That(GraphReader.DetectFormat("\nsource\ttarget\na\tb\n")).IsEqualTo(GraphFormat.EdgeList);
    }

    [Test]
    public async Task Empty_cells_are_left_out_and_blank_lines_and_a_byte_order_mark_are_ignored()
    {
        var document = GraphReader.ReadEdgeList("\uFEFFsource,target,weight,color\n\na,b,,red\n\nb,c,1,\n\n");

        await Assert.That(document.EdgeCount).IsEqualTo(2);
        await Assert.That(document.Edges[0].Attributes.Keys).IsEquivalentTo(["color"], CollectionOrdering.Matching);
        await Assert.That(document.Edges[1].Attributes.Keys).IsEquivalentTo(["weight"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Repeated_vertex_ids_are_the_same_vertex()
    {
        var document = GraphReader.ReadEdgeList("source,target\na,b\nb,a\na,a\n", directed: false);

        await Assert.That(document.IsDirected).IsFalse();
        await Assert.That(document.Vertices).IsEquivalentTo(["a", "b"], CollectionOrdering.Matching);
        await Assert.That(document.EdgeCount).IsEqualTo(3);
    }

    [Test]
    public async Task A_header_only_table_is_an_empty_graph() =>
        await Assert.That(GraphReader.ReadEdgeList("source,target\n").VertexCount).IsEqualTo(0);

    [Test]
    public async Task A_missing_source_or_target_column_fails_on_line_1()
    {
        var exception = Assert.ThrowsExactly<FormatException>(() => GraphReader.ReadEdgeList("from,to\na,b\n"));

        await Assert.That(exception.Message).Contains("line 1");
        await Assert.That(exception.Message).Contains("'source'");
        await Assert.That(exception.Message).Contains("'target'");
    }

    [Test]
    public async Task A_one_column_header_suggests_semicolons()
    {
        var exception = Assert.ThrowsExactly<FormatException>(() => GraphReader.ReadEdgeList("source;target\na;b\n"));

        await Assert.That(exception.Message).Contains("semicolon");
    }

    [Test]
    [Arguments("source,target,weight\na,b,1\nb,c\n", "line 3")]
    [Arguments("source,target\na,b\nb,c,d\n", "line 3")]
    [Arguments("source,target\n\"a\nb\",c\nd,\n", "line 4")]
    [Arguments("source,target\na,b\n,c\n", "line 3")]
    [Arguments("source,target\na,\"b\n", "line 2")]
    [Arguments("source,target\na,\"b\"x\n", "line 2")]
    [Arguments("source,target,weight,weight\na,b,1,2\n", "line 1")]
    [Arguments("source,target,Source\na,b,c\n", "line 1")]
    [Arguments("", "line 1")]
    public async Task Errors_name_the_physical_line(string text, string line)
    {
        var exception = Assert.ThrowsExactly<FormatException>(() => GraphReader.ReadEdgeList(text));

        await Assert.That(exception.Message).Contains(line);
    }

    [Test]
    public void Arguments_are_validated()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GraphReader.ReadEdgeList(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => GraphReader.ReadEdgeList("source,target", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => GraphReader.ReadEdgeList(null!, "id"));
    }
}
