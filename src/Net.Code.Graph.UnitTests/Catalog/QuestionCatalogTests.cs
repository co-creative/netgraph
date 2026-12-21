using System.Text.RegularExpressions;
using Net.Code.Graph.Site;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.UnitTests.Catalog;

/// <summary>The question catalogue, <c>docs/questions.json</c>, as the tool embeds and reads it.</summary>
public sealed partial class QuestionCatalogTests
{
    private static QuestionCatalog Catalog => QuestionCatalog.Default;

    [Test]
    public async Task The_embedded_catalogue_is_the_published_file()
    {
        var published = QuestionCatalog.Parse(File.ReadAllText(Path.Combine(Site.LlmsTxtTests.FindDocs(), "questions.json")));

        await Assert.That(Catalog.Version).IsEqualTo(1);
        await Assert.That(Catalog.ToJson()).IsEqualTo(published.ToJson());
        await Assert.That(Catalog.Questions).IsNotEmpty();
    }

    [Test]
    public async Task The_built_site_publishes_the_catalogue()
    {
        using var site = new Site.TemporarySite();
        var docs = Site.LlmsTxtTests.FindDocs();

        var result = SiteBuilder.Build(docs, site.Output);

        await Assert.That(result.Errors).IsEmpty();
        await Assert.That(site.Read("questions.json")).IsEqualTo(File.ReadAllText(Path.Combine(docs, "questions.json")).ReplaceLineEndings("\n"));
    }

    [Test]
    public async Task Keys_are_unique_and_kebab_case()
    {
        await Assert.That(Catalog.Questions.Select(question => question.Key).Distinct(StringComparer.Ordinal).Count()).IsEqualTo(Catalog.Questions.Count);
        foreach (var question in Catalog.Questions)
        {
            await Assert.That(question.Key).Matches(KebabCase());
        }
    }

    [Test]
    public async Task Every_question_is_complete()
    {
        foreach (var question in Catalog.Questions)
        {
            await Assert.That(string.IsNullOrWhiteSpace(question.Title)).IsFalse();
            await Assert.That(question.Problems).IsNotEmpty();
            await Assert.That(question.Candidates).IsNotEmpty();
            await Assert.That(question.Docs).IsNotEmpty();
            await Assert.That(Question.AppliesToValues).Contains(question.AppliesTo);
            await Assert.That(question.Candidates.Select(candidate => candidate.Algorithm).Distinct(StringComparer.Ordinal).Count()).IsEqualTo(question.Candidates.Count);
        }
    }

    [Test]
    public async Task Inputs_have_a_known_kind_and_unique_names()
    {
        foreach (var question in Catalog.Questions)
        {
            foreach (var input in question.Inputs)
            {
                await Assert.That(QuestionInput.Kinds).Contains(input.Kind);
            }
            foreach (var input in question.Inputs)
            {
                await Assert.That(input.Name).Matches(KebabCase());
            }
            foreach (var input in question.Inputs)
            {
                await Assert.That(input.Required && input.Default is not null).IsFalse().Because($"{question.Key}: {input.Name}");
            }
            await Assert.That(question.Inputs.Select(input => input.Name).Distinct(StringComparer.Ordinal).Count()).IsEqualTo(question.Inputs.Count);
        }
    }

    [Test]
    public async Task Shortest_path_has_its_inputs_candidates_and_playground_key()
    {
        var question = Catalog.Find("shortest-path")!;

        await Assert.That(question.Inputs.Where(input => input.Required).Select(input => input.Name)).IsEquivalentTo(["source", "target"], CollectionOrdering.Matching);
        var weightKey = question.Inputs.Single(input => input.Name == "weight-key");
        await Assert.That(weightKey.Required).IsFalse();
        await Assert.That(weightKey.Default).IsEqualTo("weight");
        foreach (var candidate in question.Candidates)
        {
            await Assert.That(candidate.Command).IsEqualTo("run shortest-path");
        }
        await Assert.That(question.Candidates.Select(candidate => string.Join(' ', candidate.Arguments))).IsEquivalentTo(["--algorithm dijkstra", "--algorithm bellman-ford", "--algorithm astar", "--algorithm bidirectional"], CollectionOrdering.Matching);
        await Assert.That(question.PlaygroundAsk).IsEqualTo("path");
        await Assert.That(Catalog.FindByPlaygroundAsk("path")).IsSameReferenceAs(question);
    }

    [Test]
    public async Task Unknown_keys_are_not_found()
    {
        await Assert.That(Catalog.Find("flows")).IsNull();
        await Assert.That(Catalog.FindByPlaygroundAsk("flows")).IsNull();
        Assert.ThrowsExactly<InvalidOperationException>(() => Catalog.Find("order")!.Candidate("dijkstra"));
    }

    [Test]
    public async Task Parse_rejects_a_duplicate_key_and_invalid_json()
    {
        const string Duplicate = """
            {"version":1,"questions":[
              {"key":"a","title":"A","problems":["p"],"inputs":[],"appliesTo":"both","candidates":[],"docs":[]},
              {"key":"a","title":"B","problems":["p"],"inputs":[],"appliesTo":"both","candidates":[],"docs":[]}]}
            """;

        await Assert.That(Assert.ThrowsExactly<FormatException>(() => QuestionCatalog.Parse(Duplicate)).Message).Contains("'a'");
        Assert.ThrowsExactly<FormatException>(() => QuestionCatalog.Parse("{"));
        Assert.ThrowsExactly<FormatException>(() => QuestionCatalog.Parse("{\"version\":1}"));
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KebabCase();
}
