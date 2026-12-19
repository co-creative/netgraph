using System.Text.RegularExpressions;
using Net.Code.Graph.Site;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.UnitTests.Catalog;

/// <summary>The question catalogue, <c>docs/questions.json</c>, as the tool embeds and reads it.</summary>
public sealed partial class QuestionCatalogTests
{
    private static QuestionCatalog Catalog => QuestionCatalog.Default;

    [Fact]
    public void The_embedded_catalogue_is_the_published_file()
    {
        var published = QuestionCatalog.Parse(File.ReadAllText(Path.Combine(Site.LlmsTxtTests.FindDocs(), "questions.json")));

        Assert.Equal(1, Catalog.Version);
        Assert.Equal(published.ToJson(), Catalog.ToJson());
        Assert.NotEmpty(Catalog.Questions);
    }

    [Fact]
    public void The_built_site_publishes_the_catalogue()
    {
        using var site = new Site.TemporarySite();
        var docs = Site.LlmsTxtTests.FindDocs();

        var result = SiteBuilder.Build(docs, site.Output);

        Assert.Empty(result.Errors);
        Assert.Equal(File.ReadAllText(Path.Combine(docs, "questions.json")).ReplaceLineEndings("\n"), site.Read("questions.json"));
    }

    [Fact]
    public void Keys_are_unique_and_kebab_case()
    {
        Assert.Equal(Catalog.Questions.Count, Catalog.Questions.Select(question => question.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.All(Catalog.Questions, question => Assert.Matches(KebabCase(), question.Key));
    }

    [Fact]
    public void Every_question_is_complete()
    {
        Assert.All(Catalog.Questions, question =>
        {
            Assert.False(string.IsNullOrWhiteSpace(question.Title), question.Key);
            Assert.NotEmpty(question.Problems);
            Assert.NotEmpty(question.Candidates);
            Assert.NotEmpty(question.Docs);
            Assert.Contains(question.AppliesTo, Question.AppliesToValues);
            Assert.Equal(question.Candidates.Count, question.Candidates.Select(candidate => candidate.Algorithm).Distinct(StringComparer.Ordinal).Count());
        });
    }

    [Fact]
    public void Inputs_have_a_known_kind_and_unique_names()
    {
        Assert.All(Catalog.Questions, question =>
        {
            Assert.All(question.Inputs, input => Assert.Contains(input.Kind, QuestionInput.Kinds));
            Assert.All(question.Inputs, input => Assert.Matches(KebabCase(), input.Name));
            Assert.All(question.Inputs, input => Assert.False(input.Required && input.Default is not null, $"{question.Key}: {input.Name}"));
            Assert.Equal(question.Inputs.Count, question.Inputs.Select(input => input.Name).Distinct(StringComparer.Ordinal).Count());
        });
    }

    [Fact]
    public void Shortest_path_has_its_inputs_candidates_and_playground_key()
    {
        var question = Catalog.Find("shortest-path")!;

        Assert.Equal(["source", "target"], question.Inputs.Where(input => input.Required).Select(input => input.Name));
        var weightKey = question.Inputs.Single(input => input.Name == "weight-key");
        Assert.False(weightKey.Required);
        Assert.Equal("weight", weightKey.Default);
        Assert.All(question.Candidates, candidate => Assert.Equal("run shortest-path", candidate.Command));
        Assert.Equal(
            ["--algorithm dijkstra", "--algorithm bellman-ford", "--algorithm astar", "--algorithm bidirectional"],
            question.Candidates.Select(candidate => string.Join(' ', candidate.Arguments)));
        Assert.Equal("path", question.PlaygroundAsk);
        Assert.Same(question, Catalog.FindByPlaygroundAsk("path"));
    }

    [Fact]
    public void Unknown_keys_are_not_found()
    {
        Assert.Null(Catalog.Find("flows"));
        Assert.Null(Catalog.FindByPlaygroundAsk("flows"));
        Assert.Throws<InvalidOperationException>(() => Catalog.Find("order")!.Candidate("dijkstra"));
    }

    [Fact]
    public void Parse_rejects_a_duplicate_key_and_invalid_json()
    {
        const string Duplicate = """
            {"version":1,"questions":[
              {"key":"a","title":"A","problems":["p"],"inputs":[],"appliesTo":"both","candidates":[],"docs":[]},
              {"key":"a","title":"B","problems":["p"],"inputs":[],"appliesTo":"both","candidates":[],"docs":[]}]}
            """;

        Assert.Contains("'a'", Assert.Throws<FormatException>(() => QuestionCatalog.Parse(Duplicate)).Message, StringComparison.Ordinal);
        Assert.Throws<FormatException>(() => QuestionCatalog.Parse("{"));
        Assert.Throws<FormatException>(() => QuestionCatalog.Parse("{\"version\":1}"));
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KebabCase();
}
