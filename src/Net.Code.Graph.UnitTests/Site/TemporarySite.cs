using Net.Code.Graph.Site;

namespace Net.Code.Graph.UnitTests.Site;

/// <summary>A docs folder in a temporary directory, built into a site next to it.</summary>
internal sealed class TemporarySite : IDisposable
{
    public const string SiteUrl = "https://example.github.io/test/";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "site-tests-" + Guid.NewGuid().ToString("N"));

    public string Docs => Path.Combine(_root, "docs");

    public string Output => Path.Combine(_root, "out");

    /// <summary>Writes pages and a <c>site.json</c> whose sections are given as JSON.</summary>
    public void Write(string sections, string extra, params (string Path, string Text)[] files)
    {
        foreach (var (path, text) in files)
        {
            var file = Path.Combine(Docs, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }

        File.WriteAllText(Path.Combine(Docs, "site.json"), $$"""
            {
              "title": "Test", "description": "A test site.", "repository": "https://github.com/example/test",
              "siteUrl": "{{SiteUrl}}", "optionalFolders": [ "playground" ],
              {{extra}}
              "sections": {{sections}}
            }
            """);
    }

    public SiteBuildResult Build() => SiteBuilder.Build(Docs, Output);

    public string Read(string path) => File.ReadAllText(Path.Combine(Output, path)).ReplaceLineEndings("\n");

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
