extern alias PlaygroundApp;

using System.CommandLine;
using System.Text.RegularExpressions;
using Net.Code.Graph.Tool;
using Net.Code.Graph.Tool.Catalog;
using Net.Code.Graph.UnitTests.Tooling;
using PlaygroundAnalyses = PlaygroundApp::Net.Code.Graph.Playground.Analyses;

namespace Net.Code.Graph.UnitTests.Catalog;

/// <summary>
/// The catalogue kept in step with what it names: the rows of <c>docs/PROBLEMS.md</c>, the playground's questions,
/// the <c>graph run</c> commands and the documentation pages.
/// </summary>
public sealed partial class QuestionCatalogConsistencyTests
{
    private static readonly string Docs = Site.LlmsTxtTests.FindDocs();

    private static QuestionCatalog Catalog => QuestionCatalog.Default;

    [Test]
    public async Task Problems_page_and_catalogue_agree()
    {
        await Assert.That(ProblemsPageMismatches(Catalog, File.ReadAllText(Path.Combine(Docs, "PROBLEMS.md")))).IsEmpty();
    }

    [Test]
    public async Task A_row_with_an_unknown_playground_key_is_named()
    {
        const string Page = """
            | Problem | Graph question and algorithms | Read and try |
            |---|---|---|
            | Moving goods through pipes | `graph solve max-flow` Maximum flow. | [Playground](https://co-creative.github.io/netgraph/playground/?sample=flow-network&ask=flows) |
            """;

        var mismatches = ProblemsPageMismatches(Catalog, Page);

        await Assert.That(mismatches).Contains(mismatch => mismatch.Contains("Moving goods through pipes", StringComparison.Ordinal) && mismatch.Contains("'flows'", StringComparison.Ordinal));
        await Assert.That(mismatches).Contains(mismatch => mismatch.Contains("shortest-path", StringComparison.Ordinal));
    }

    [Test]
    public async Task A_row_with_an_unknown_question_key_is_named()
    {
        const string Page = """
            | Problem | Graph question and algorithms | Read and try |
            |---|---|---|
            | Something new | `graph solve flows` Flows. | |
            """;

        await Assert.That(ProblemsPageMismatches(Catalog, Page)).Contains(mismatch => mismatch.Contains("Something new", StringComparison.Ordinal) && mismatch.Contains("'flows'", StringComparison.Ordinal));
    }

    [Test]
    public async Task Every_playground_question_is_in_the_catalogue()
    {
        foreach (var analysis in PlaygroundAnalyses.All)
        {
            await Assert.That(Catalog.FindByPlaygroundAsk(analysis.Key)).IsNotNull();
        }
        foreach (var question in Catalog.Questions.Where(question => question.PlaygroundAsk is not null))
        {
            await Assert.That(PlaygroundAnalyses.Find(question.PlaygroundAsk)).IsNotNull();
        }
    }

    [Test]
    public async Task Every_candidate_is_a_run_command_with_its_options()
    {
        var root = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());

        foreach (var question in Catalog.Questions)
        {
            foreach (var candidate in question.Candidates)
            {
                var command = Find(root, candidate.Command);
                await Assert.That(command is not null).IsTrue().Because($"{question.Key}: '{candidate.Command}' is not a command.");
                await Assert.That(candidate.Command.StartsWith("run ", StringComparison.Ordinal)).IsTrue().Because($"{question.Key}: '{candidate.Command}' is not a run command.");
                foreach (var option in candidate.Arguments.Where(argument => argument.StartsWith("--", StringComparison.Ordinal)))
                {
                    await Assert.That(command!.Options.Any(known => known.Name == option)).IsTrue().Because($"{question.Key}: '{candidate.Command}' has no option '{option}'.");
                }
            }

            foreach (var input in question.Inputs)
            {
                await Assert.That(question.Candidates.Any(candidate => Find(root, candidate.Command)!.Options.Any(option => option.Name == "--" + input.Name))).IsTrue().Because($"{question.Key}: no candidate takes '--{input.Name}'.");
            }
        }
    }

    [Test]
    public async Task Every_docs_link_is_a_page()
    {
        foreach (var pair in Catalog.Questions.SelectMany(question => question.Docs.Select(link => (question.Key, link))))
        {
            await Assert.That(File.Exists(Path.Combine(Docs, pair.link))).IsTrue().Because($"{pair.Key}: '{pair.link}' is not a page in docs/.");
        }
    }

    /// <summary>Everything in the problems page that disagrees with the catalogue, each naming the row or the question.</summary>
    private static List<string> ProblemsPageMismatches(QuestionCatalog catalog, string page)
    {
        var mismatches = new List<string>();
        var shown = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in page.ReplaceLineEndings("\n").Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).Skip(1))
        {
            var cells = line.Split('|');
            var problem = cells[1].Trim();
            foreach (Match key in SolveKey().Matches(cells[2]))
            {
                var value = key.Groups[1].Value;
                shown.Add(value);
                if (catalog.Find(value) is null)
                {
                    mismatches.Add($"Row '{problem}' shows 'graph solve {value}', but the catalogue has no question '{value}'.");
                }
            }

            foreach (Match ask in AskKey().Matches(line))
            {
                if (catalog.FindByPlaygroundAsk(ask.Groups[1].Value) is null)
                {
                    mismatches.Add($"Row '{problem}' links the playground with ask key '{ask.Groups[1].Value}', which no question has.");
                }
            }
        }

        mismatches.AddRange(catalog.Questions
            .Where(question => !shown.Contains(question.Key))
            .Select(question => $"No row of the problems page shows 'graph solve {question.Key}'."));
        return mismatches;
    }

    private static Command? Find(Command root, string path) =>
        path.Split(' ').Aggregate<string, Command?>(root, (command, name) => command?.Subcommands.FirstOrDefault(subcommand => subcommand.Name == name));

    [GeneratedRegex(@"`graph solve ([a-z0-9-]+)`")]
    private static partial Regex SolveKey();

    [GeneratedRegex(@"[?&]ask=([A-Za-z0-9_-]+)")]
    private static partial Regex AskKey();
}
