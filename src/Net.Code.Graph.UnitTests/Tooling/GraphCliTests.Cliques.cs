using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    private const string FriendsDot = "graph { Ann -- Bo; Ann -- Cy; Bo -- Cy; Cy -- Di; Bo -- Di; Di -- Ed; }";

    [Test]
    public async Task Run_cliques_lists_maximal_cliques_largest_first()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("friends.dot", FriendsDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "cliques", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("cliqueCount: 3");
        await Assert.That(console.OutputText).Contains("clique[0]: Ann, Bo, Cy");
        await Assert.That(console.OutputText).Contains("clique[1]: Bo, Cy, Di");
        await Assert.That(console.OutputText).Contains("clique[2]: Di, Ed");
    }

    [Test]
    public async Task Run_cliques_with_maximum_prints_one_largest_clique_as_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("friends.dot", FriendsDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "cliques", "--input", inputPath, "--maximum", "--json"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        var cliques = document.RootElement.GetProperty("cliques");
        await Assert.That(cliques.GetArrayLength()).IsEqualTo(1);
        await Assert.That(cliques[0].GetArrayLength()).IsEqualTo(3);
    }

    [Test]
    public async Task Run_vertex_cover_prints_a_cover()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("star.dot", "graph { hub -- a; hub -- b; hub -- c; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "vertex-cover", "--input", inputPath], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputText).Contains("size: 2");
        await Assert.That(console.OutputText).Contains("vertices: hub, a");
    }
}
