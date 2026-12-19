using Net.Code.Graph.Tool.Catalog;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>The address the documentation site is published at.</summary>
    private const string SiteUrl = "https://jhgbrt.github.io/graph/";

    /// <summary>
    /// The site address of a page linked relative to <c>docs/</c>, such as <c>SHORTEST_PATHS.md</c>: Markdown pages
    /// are published as HTML, and a folder's <c>README.md</c> as its <c>index.html</c>.
    /// </summary>
    private static string PageUrl(string docsLink)
    {
        var page = docsLink.EndsWith("README.md", StringComparison.Ordinal)
            ? docsLink[..^"README.md".Length] + "index.html"
            : docsLink.EndsWith(".md", StringComparison.Ordinal) ? docsLink[..^3] + ".html" : docsLink;
        return SiteUrl + page;
    }

    /// <summary>The question with a key, or a usage error that points to <c>graph questions</c>.</summary>
    private static Question FindQuestion(string key) =>
        QuestionCatalog.Default.Find(key)
            ?? throw CliException.Usage($"There is no question '{key}'.", CliHints.QuestionList);

    internal sealed partial class CommandRuntime
    {
        public int Questions(Invocation invocation, string? key) =>
            ExecuteCommon(invocation, () =>
            {
                var catalog = QuestionCatalog.Default;
                IReadOnlyList<Question> questions = key is null ? catalog.Questions : [FindQuestion(key)];
                if (invocation.Json)
                {
                    WriteJson(invocation, new QuestionsPayload { Version = catalog.Version, Questions = questions });
                    return ExitCodes.Success;
                }

                if (key is null)
                {
                    var width = questions.Max(question => question.Key.Length) + 2;
                    foreach (var question in questions)
                    {
                        _console.WriteLine(question.Key.PadRight(width) + question.Title);
                    }

                    return ExitCodes.Success;
                }

                WriteQuestion(questions[0]);
                return ExitCodes.Success;
            });

        private void WriteQuestion(Question question)
        {
            _console.WriteLine($"key: {question.Key}");
            _console.WriteLine($"title: {question.Title}");
            _console.WriteLine($"appliesTo: {question.AppliesTo}");
            _console.WriteLine($"problems: {string.Join("; ", question.Problems)}");
            _console.WriteLine($"inputs: {(question.Inputs.Count == 0 ? "none" : string.Join(", ", question.Inputs.Select(Describe)))}");
            _console.WriteLine("candidates:");
            foreach (var candidate in question.Candidates)
            {
                _console.WriteLine($"  {candidate.Algorithm}: {string.Join(' ', ["graph", candidate.Command, .. candidate.Arguments])}");
            }

            _console.WriteLine($"docs: {string.Join(", ", question.Docs.Select(PageUrl))}");
            if (question.PlaygroundAsk is not null)
            {
                _console.WriteLine($"playground: {question.PlaygroundAsk}");
            }

            static string Describe(QuestionInput input) =>
                $"--{input.Name} ({input.Kind}{(input.Required ? ", required" : input.Default is null ? string.Empty : $", default {input.Default}")})";
        }
    }
}
