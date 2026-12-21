using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.UnitTests.Serialization;

public sealed class EdgeListVertexTableTests
{
    [Test]
    public async Task The_vertex_table_adds_isolated_vertices_and_vertex_attributes_in_table_order()
    {
        var document = GraphReader.ReadEdgeList(
            "source,target\nb,a\n",
            "name,id,population\nAntwerp,a,530000\nBrussels,b,\nX,x,0\n");

        await Assert.That(document.Vertices).IsEquivalentTo(["a", "b", "x"], CollectionOrdering.Matching);
        var graph = document.DirectedGraph!;
        await Assert.That(graph.OutDegree("x") + graph.InDegree("x")).IsEqualTo(0);
        await Assert.That(document.VertexAttributes["a"]["name"]).IsEqualTo("Antwerp");
        await Assert.That(document.VertexAttributes["a"]["population"]).IsEqualTo("530000");
        await Assert.That(document.VertexAttributes["b"].Keys).IsEquivalentTo(["name"], CollectionOrdering.Matching);
        await Assert.That(document.VertexAttributes["x"]["population"]).IsEqualTo("0");
    }

    [Test]
    public async Task Directed_false_gives_an_undirected_graph()
    {
        var document = GraphReader.ReadEdgeList("source,target\na,b\n", "id\na\nb\nc\n", directed: false);

        await Assert.That(document.IsDirected).IsFalse();
        await Assert.That(document.VertexCount).IsEqualTo(3);
        await Assert.That(document.UndirectedGraph!.Degree("c")).IsEqualTo(0);
    }

    [Test]
    public async Task The_vertex_table_may_be_tab_separated() =>
        await Assert.That(GraphReader.ReadEdgeList("source,target\na,b\n", "id\tw\na\t1\nb\t2\n").VertexAttributes["a"]["w"]).IsEqualTo("1");

    [Test]
    public async Task An_edge_endpoint_missing_from_the_vertex_table_names_the_edge_line_and_the_vertex()
    {
        var exception = Assert.ThrowsExactly<FormatException>(() =>
            GraphReader.ReadEdgeList("source,target\na,b\nb,c\n", "id\na\nb\n"));

        await Assert.That(exception.Message).Contains("line 3");
        await Assert.That(exception.Message).Contains("'c'");
    }

    [Test]
    [Arguments("name\na\n", "line 1")]
    [Arguments("id\na\na\n", "line 3")]
    [Arguments("id,w\na\n", "line 2")]
    [Arguments("id,w\n,1\n", "line 2")]
    public async Task Vertex_table_errors_name_the_vertex_table_and_the_line(string vertices, string line)
    {
        var exception = Assert.ThrowsExactly<FormatException>(() => GraphReader.ReadEdgeList("source,target\n", vertices));

        await Assert.That(exception.Message).Contains("vertex table", StringComparison.OrdinalIgnoreCase);
        await Assert.That(exception.Message).Contains(line);
    }
}
