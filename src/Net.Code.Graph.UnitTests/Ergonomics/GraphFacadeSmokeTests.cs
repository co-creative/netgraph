using Net.Code.Graph;

namespace Net.Code.Graph.UnitTests.Ergonomics;

public sealed class GraphFacadeSmokeTests
{
    [Test]
    public async Task Graph_facade_type_is_available()
    {
        await Assert.That(typeof(Graph).FullName).IsEqualTo("Net.Code.Graph.Graph");
    }
}
