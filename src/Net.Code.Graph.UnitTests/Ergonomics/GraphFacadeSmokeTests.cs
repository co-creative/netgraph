using Net.Code.Graph;

namespace Net.Code.Graph.UnitTests.Ergonomics;

public sealed class GraphFacadeSmokeTests
{
    [Fact]
    public void Graph_facade_type_is_available()
    {
        Assert.Equal("Net.Code.Graph.Graph", typeof(Graph).FullName);
    }
}
