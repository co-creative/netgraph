using Cocona.Command;
using Microsoft.Extensions.DependencyInjection;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

public sealed class CliSurfaceTests
{
    private static readonly string SnapshotPath = Path.Combine(AppContext.BaseDirectory, "Tooling", "CliSurface.1.0.0.json");

    [Fact]
    public void Command_surface_matches_the_1_0_0_snapshot()
    {
        using var app = GraphCli.CreateApp([], new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser(), CancellationToken.None);
        var actual = CliSurface.FromCocona(app.Services.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection()).ToJson();

        var expected = File.ReadAllText(SnapshotPath).ReplaceLineEndings("\n");
        if (actual != expected)
        {
            File.WriteAllText(Path.ChangeExtension(SnapshotPath, ".actual.json"), actual);
        }

        Assert.Equal(expected, actual);
    }
}
