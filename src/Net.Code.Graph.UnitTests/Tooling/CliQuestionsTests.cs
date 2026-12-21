using System.Text.Json;
using System.Text.Json.Nodes;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>graph questions</c>: the question catalogue, listed or one question in full.</summary>
public sealed class CliQuestionsTests
{
    private static readonly string Published = Path.Combine(Site.LlmsTxtTests.FindDocs(), "questions.json");

    [Test]
    public async Task Lists_every_key_and_title()
    {
        var (exitCode, console) = await RunAsync("questions");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines.Count).IsEqualTo(QuestionCatalog.Default.Questions.Count);
        await Assert.That(console.OutputLines).Contains(line => line.StartsWith("shortest-path ", StringComparison.Ordinal) && line.EndsWith(" Shortest path", StringComparison.Ordinal));
        await Assert.That(console.ErrorLines).IsEmpty();
    }

    [Test]
    public async Task Shows_one_question_in_full()
    {
        var (exitCode, console) = await RunAsync("questions shortest-path");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.OutputLines).Contains("key: shortest-path");
        await Assert.That(console.OutputLines).Contains("title: Shortest path");
        await Assert.That(console.OutputLines).Contains("inputs: --source (vertex, required), --target (vertex, required), --weight-key (attribute, default weight), --heuristic-key (attribute)");
        await Assert.That(console.OutputLines).Contains("  bellman-ford: graph run shortest-path --algorithm bellman-ford");
        await Assert.That(console.OutputLines).Contains("playground: path");
    }

    [Test]
    public async Task List_as_json_equals_the_published_catalogue()
    {
        var (exitCode, console) = await RunAsync("questions --json");

        var payload = JsonNode.Parse(console.OutputText)!;
        var published = JsonNode.Parse(File.ReadAllText(Published))!;
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload["command"]!.GetValue<string>()).IsEqualTo("questions");
        await Assert.That(payload["schemaVersion"]!.GetValue<int>()).IsEqualTo(1);
        await Assert.That(payload["version"]!.GetValue<int>()).IsEqualTo(published["version"]!.GetValue<int>());
        await Assert.That(JsonNode.DeepEquals(published["questions"], payload["questions"])).IsTrue().Because("The questions differ from docs/questions.json.");
    }

    [Test]
    public async Task One_question_as_json_is_its_catalogue_entry()
    {
        var (exitCode, console) = await RunAsync("questions matching --json");

        var questions = JsonNode.Parse(console.OutputText)!["questions"]!.AsArray();
        var published = JsonNode.Parse(File.ReadAllText(Published))!["questions"]!.AsArray().Single(question => question!["key"]!.GetValue<string>() == "matching");
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(JsonNode.DeepEquals(published, (await Assert.That(questions).HasSingleItem()))).IsTrue();
    }

    [Test]
    public async Task An_unknown_key_is_a_usage_error_that_lists_the_questions()
    {
        var (exitCode, console) = await RunAsync("questions flows --json");

        using var payload = JsonDocument.Parse(console.OutputText);
        var error = payload.RootElement.GetProperty("error");
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("usage-error");
        await Assert.That(error.GetProperty("message").GetString()).Contains("'flows'");
        await Assert.That(error.GetProperty("hint").GetString()).Contains("'graph questions'");
    }

    private static async Task<(int ExitCode, RecordingConsole Console)> RunAsync(string commandLine)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(commandLine.Split(' '), console, new FakeProcessRunner());
        return (exitCode, console);
    }
}
