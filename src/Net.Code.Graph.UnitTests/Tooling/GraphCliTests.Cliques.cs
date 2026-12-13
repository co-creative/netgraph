using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed partial class GraphCliTests
{
    private const string FriendsDot = "graph { Ann -- Bo; Ann -- Cy; Bo -- Cy; Cy -- Di; Bo -- Di; Di -- Ed; }";

    [Fact]
    public async Task Run_cliques_lists_maximal_cliques_largest_first()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("friends.dot", FriendsDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "cliques", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("cliqueCount: 3", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("clique[0]: Ann, Bo, Cy", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("clique[1]: Bo, Cy, Di", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("clique[2]: Di, Ed", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_cliques_with_maximum_prints_one_largest_clique_as_json()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("friends.dot", FriendsDot);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "cliques", "--input", inputPath, "--maximum", "--json"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        var cliques = document.RootElement.GetProperty("cliques");
        Assert.Equal(1, cliques.GetArrayLength());
        Assert.Equal(3, cliques[0].GetArrayLength());
    }

    [Fact]
    public async Task Run_vertex_cover_prints_a_cover()
    {
        using var temp = new TempDirectory();
        var inputPath = temp.WriteFile("star.dot", "graph { hub -- a; hub -- b; hub -- c; }");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["run", "vertex-cover", "--input", inputPath], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.Contains("size: 2", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("vertices: hub, a", console.OutputText, StringComparison.Ordinal);
    }
}
