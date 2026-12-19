using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class EdgeListReaderTests
{
    [Fact]
    public void Reads_capacities_from_a_spreadsheet_export()
    {
        var document = GraphReader.Read("source,target,capacity\ns,a,4\na,t,\"2\"\n", GraphFormat.EdgeList);

        Assert.Equal(GraphFormat.EdgeList, document.Format);
        Assert.True(document.IsDirected);
        Assert.Equal(["s", "a", "t"], document.Vertices);
        Assert.Equal([("s", "a"), ("a", "t")], document.Edges.Select(e => (e.Source, e.Target)));
        Assert.Equal(["4", "2"], document.Edges.Select(e => e.Attributes["capacity"]));
        Assert.Empty(document.GraphAttributes);
        Assert.All(document.VertexAttributes.Values, Assert.Empty);
    }

    [Fact]
    public void Source_and_target_columns_may_come_anywhere_and_in_any_case()
    {
        var document = GraphReader.ReadEdgeList("weight,Target,SOURCE\n2.5,b,a");

        var edge = Assert.Single(document.Edges);
        Assert.Equal(("a", "b"), (edge.Source, edge.Target));
        Assert.Equal("2.5", edge.Attributes["weight"]);
        Assert.Equal("weight", document.InferWeightAttribute());
    }

    [Fact]
    public void Quoted_cells_hold_delimiters_quotes_and_line_breaks()
    {
        var document = GraphReader.ReadEdgeList("source,target,note\r\n\"a,b\",\"say \"\"hi\"\"\",\"two\r\nlines\"\r\n");

        var edge = Assert.Single(document.Edges);
        Assert.Equal("a,b", edge.Source);
        Assert.Equal("say \"hi\"", edge.Target);
        Assert.Equal("two\r\nlines", edge.Attributes["note"]);
    }

    [Fact]
    public void Tab_separated_when_the_header_has_a_tab_and_no_comma()
    {
        var document = GraphReader.ReadEdgeList("source\ttarget\tlabel\na\tb\tx,y\n");

        var edge = Assert.Single(document.Edges);
        Assert.Equal(("a", "b"), (edge.Source, edge.Target));
        Assert.Equal("x,y", edge.Attributes["label"]);
    }

    [Fact]
    public void The_delimiter_comes_from_the_header_after_leading_blank_lines()
    {
        var document = GraphReader.ReadEdgeList("\n\r\nsource\ttarget\na\tb\n");

        Assert.Equal(("a", "b"), (document.Edges[0].Source, document.Edges[0].Target));
        Assert.Equal(GraphFormat.EdgeList, GraphReader.DetectFormat("\nsource\ttarget\na\tb\n"));
    }

    [Fact]
    public void Empty_cells_are_left_out_and_blank_lines_and_a_byte_order_mark_are_ignored()
    {
        var document = GraphReader.ReadEdgeList("\uFEFFsource,target,weight,color\n\na,b,,red\n\nb,c,1,\n\n");

        Assert.Equal(2, document.EdgeCount);
        Assert.Equal(["color"], document.Edges[0].Attributes.Keys);
        Assert.Equal(["weight"], document.Edges[1].Attributes.Keys);
    }

    [Fact]
    public void Repeated_vertex_ids_are_the_same_vertex()
    {
        var document = GraphReader.ReadEdgeList("source,target\na,b\nb,a\na,a\n", directed: false);

        Assert.False(document.IsDirected);
        Assert.Equal(["a", "b"], document.Vertices);
        Assert.Equal(3, document.EdgeCount);
    }

    [Fact]
    public void A_header_only_table_is_an_empty_graph() =>
        Assert.Equal(0, GraphReader.ReadEdgeList("source,target\n").VertexCount);

    [Fact]
    public void A_missing_source_or_target_column_fails_on_line_1()
    {
        var exception = Assert.Throws<FormatException>(() => GraphReader.ReadEdgeList("from,to\na,b\n"));

        Assert.Contains("line 1", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'source'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'target'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_one_column_header_suggests_semicolons()
    {
        var exception = Assert.Throws<FormatException>(() => GraphReader.ReadEdgeList("source;target\na;b\n"));

        Assert.Contains("semicolon", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("source,target,weight\na,b,1\nb,c\n", "line 3")]
    [InlineData("source,target\na,b\nb,c,d\n", "line 3")]
    [InlineData("source,target\n\"a\nb\",c\nd,\n", "line 4")]
    [InlineData("source,target\na,b\n,c\n", "line 3")]
    [InlineData("source,target\na,\"b\n", "line 2")]
    [InlineData("source,target\na,\"b\"x\n", "line 2")]
    [InlineData("source,target,weight,weight\na,b,1,2\n", "line 1")]
    [InlineData("source,target,Source\na,b,c\n", "line 1")]
    [InlineData("", "line 1")]
    public void Errors_name_the_physical_line(string text, string line)
    {
        var exception = Assert.Throws<FormatException>(() => GraphReader.ReadEdgeList(text));

        Assert.Contains(line, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Arguments_are_validated()
    {
        Assert.Throws<ArgumentNullException>(() => GraphReader.ReadEdgeList(null!));
        Assert.Throws<ArgumentNullException>(() => GraphReader.ReadEdgeList("source,target", null!));
        Assert.Throws<ArgumentNullException>(() => GraphReader.ReadEdgeList(null!, "id"));
    }
}
