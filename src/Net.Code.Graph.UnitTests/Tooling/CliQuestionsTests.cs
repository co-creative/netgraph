using System.Text.Json;
using System.Text.Json.Nodes;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Catalog;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>graph questions</c>: the question catalogue, listed or one question in full.</summary>
public sealed class CliQuestionsTests
{
    private static readonly string Published = Path.Combine(Site.LlmsTxtTests.FindDocs(), "questions.json");

    [Fact]
    public async Task Lists_every_key_and_title()
    {
        var (exitCode, console) = await RunAsync("questions");

        Assert.Equal(0, exitCode);
        Assert.Equal(QuestionCatalog.Default.Questions.Count, console.OutputLines.Count);
        Assert.Contains(console.OutputLines, line => line.StartsWith("shortest-path ", StringComparison.Ordinal) && line.EndsWith(" Shortest path", StringComparison.Ordinal));
        Assert.Empty(console.ErrorLines);
    }

    [Fact]
    public async Task Shows_one_question_in_full()
    {
        var (exitCode, console) = await RunAsync("questions shortest-path");

        Assert.Equal(0, exitCode);
        Assert.Contains("key: shortest-path", console.OutputLines);
        Assert.Contains("title: Shortest path", console.OutputLines);
        Assert.Contains("inputs: --source (vertex, required), --target (vertex, required), --weight-key (attribute, default weight), --heuristic-key (attribute)", console.OutputLines);
        Assert.Contains("  bellman-ford: graph run shortest-path --algorithm bellman-ford", console.OutputLines);
        Assert.Contains("playground: path", console.OutputLines);
    }

    [Fact]
    public async Task List_as_json_equals_the_published_catalogue()
    {
        var (exitCode, console) = await RunAsync("questions --json");

        var payload = JsonNode.Parse(console.OutputText)!;
        var published = JsonNode.Parse(File.ReadAllText(Published))!;
        Assert.Equal(0, exitCode);
        Assert.Equal("questions", payload["command"]!.GetValue<string>());
        Assert.Equal(1, payload["schemaVersion"]!.GetValue<int>());
        Assert.Equal(published["version"]!.GetValue<int>(), payload["version"]!.GetValue<int>());
        Assert.True(JsonNode.DeepEquals(published["questions"], payload["questions"]), "The questions differ from docs/questions.json.");
    }

    [Fact]
    public async Task One_question_as_json_is_its_catalogue_entry()
    {
        var (exitCode, console) = await RunAsync("questions matching --json");

        var questions = JsonNode.Parse(console.OutputText)!["questions"]!.AsArray();
        var published = JsonNode.Parse(File.ReadAllText(Published))!["questions"]!.AsArray().Single(question => question!["key"]!.GetValue<string>() == "matching");
        Assert.Equal(0, exitCode);
        Assert.True(JsonNode.DeepEquals(published, Assert.Single(questions)));
    }

    [Fact]
    public async Task An_unknown_key_is_a_usage_error_that_lists_the_questions()
    {
        var (exitCode, console) = await RunAsync("questions flows --json");

        using var payload = JsonDocument.Parse(console.OutputText);
        var error = payload.RootElement.GetProperty("error");
        Assert.Equal(1, exitCode);
        Assert.Equal("usage-error", error.GetProperty("code").GetString());
        Assert.Contains("'flows'", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Contains("'graph questions'", error.GetProperty("hint").GetString(), StringComparison.Ordinal);
    }

    private static async Task<(int ExitCode, RecordingConsole Console)> RunAsync(string commandLine)
    {
        var console = new RecordingConsole();
        var exitCode = await GraphCli.RunAsync(commandLine.Split(' '), console, new FakeProcessRunner());
        return (exitCode, console);
    }
}
