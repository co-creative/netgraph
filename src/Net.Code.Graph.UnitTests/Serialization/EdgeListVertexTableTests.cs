using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class EdgeListVertexTableTests
{
    [Fact]
    public void The_vertex_table_adds_isolated_vertices_and_vertex_attributes_in_table_order()
    {
        var document = GraphReader.ReadEdgeList(
            "source,target\nb,a\n",
            "name,id,population\nAntwerp,a,530000\nBrussels,b,\nX,x,0\n");

        Assert.Equal(["a", "b", "x"], document.Vertices);
        var graph = document.DirectedGraph!;
        Assert.Equal(0, graph.OutDegree("x") + graph.InDegree("x"));
        Assert.Equal("Antwerp", document.VertexAttributes["a"]["name"]);
        Assert.Equal("530000", document.VertexAttributes["a"]["population"]);
        Assert.Equal(["name"], document.VertexAttributes["b"].Keys);
        Assert.Equal("0", document.VertexAttributes["x"]["population"]);
    }

    [Fact]
    public void Directed_false_gives_an_undirected_graph()
    {
        var document = GraphReader.ReadEdgeList("source,target\na,b\n", "id\na\nb\nc\n", directed: false);

        Assert.False(document.IsDirected);
        Assert.Equal(3, document.VertexCount);
        Assert.Equal(0, document.UndirectedGraph!.Degree("c"));
    }

    [Fact]
    public void The_vertex_table_may_be_tab_separated() =>
        Assert.Equal("1", GraphReader.ReadEdgeList("source,target\na,b\n", "id\tw\na\t1\nb\t2\n").VertexAttributes["a"]["w"]);

    [Fact]
    public void An_edge_endpoint_missing_from_the_vertex_table_names_the_edge_line_and_the_vertex()
    {
        var exception = Assert.Throws<FormatException>(() =>
            GraphReader.ReadEdgeList("source,target\na,b\nb,c\n", "id\na\nb\n"));

        Assert.Contains("line 3", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'c'", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("name\na\n", "line 1")]
    [InlineData("id\na\na\n", "line 3")]
    [InlineData("id,w\na\n", "line 2")]
    [InlineData("id,w\n,1\n", "line 2")]
    public void Vertex_table_errors_name_the_vertex_table_and_the_line(string vertices, string line)
    {
        var exception = Assert.Throws<FormatException>(() => GraphReader.ReadEdgeList("source,target\n", vertices));

        Assert.Contains("vertex table", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(line, exception.Message, StringComparison.Ordinal);
    }
}
