using System.CommandLine;
using System.Text.RegularExpressions;
using Net.Code.Graph.Site;
using Net.Code.Graph.Tool;
using Net.Code.Graph.UnitTests.Tooling;

namespace Net.Code.Graph.UnitTests.Site;

/// <summary>
/// The agent skill (<c>docs/agent-skill/SKILL.md</c>) and the agent guide (<c>docs/AI_AGENTS.md</c>): the skill is
/// published as a raw Markdown file outside the navigation, and every <c>graph</c> command either file names exists in
/// the command tree.
/// </summary>
public sealed partial class AgentSkillTests : IDisposable
{
    private readonly TemporarySite _site = new();

    public void Dispose() => _site.Dispose();

    [Fact]
    public void The_skill_starts_with_front_matter_naming_it_and_has_no_csharp_blocks()
    {
        var skill = ReadDocs("agent-skill/SKILL.md");

        Assert.Matches(@"\A---\nname: [a-z0-9-]+\ndescription: \S[^\n]+\n---\n", skill);
        Assert.DoesNotContain("```csharp", skill, StringComparison.Ordinal);
    }

    [Fact]
    public void The_skill_is_published_as_markdown_and_left_out_of_the_navigation_and_llms_txt()
    {
        var result = SiteBuilder.Build(LlmsTxtTests.FindDocs(), _site.Output);

        Assert.Empty(result.Errors);
        Assert.StartsWith("---\nname: ", _site.Read("agent-skill/SKILL.md"), StringComparison.Ordinal);
        Assert.DoesNotContain("agent-skill", _site.Read("llms.txt"), StringComparison.Ordinal);
        Assert.Contains("https://jhgbrt.github.io/graph/AI_AGENTS.md", _site.Read("llms.txt"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("agent-skill/SKILL.md", 8)]
    [InlineData("AI_AGENTS.md", 6)]
    public void Every_graph_command_named_in_the_agent_docs_exists(string page, int atLeast)
    {
        var lines = GraphCommandLines(ReadDocs(page));

        Assert.True(lines.Count >= atLeast, $"{page} names {lines.Count} graph command lines; expected at least {atLeast}.");
        Assert.DoesNotContain(lines, line => !Exists(CreateTree(), line));
    }

    [Theory]
    [InlineData("graph advise --input deps.dot", false)]
    [InlineData("graph solve order --input deps.dot", true)]
    [InlineData("graph run min-cost-flow --input net.dot --source s --target t", false)]
    [InlineData("graph generate hypercube --dimension 3", false)]
    [InlineData("graph run", true)]
    [InlineData("graph run <algorithm>", true)]
    [InlineData("graph run topological-sort --input - --json", true)]
    [InlineData("graph view route-map.dot", true)]
    [InlineData("graph schema run shortest-path", true)]
    [InlineData("graph --help", true)]
    public void The_command_check_tells_real_commands_from_unknown_ones(string line, bool exists) =>
        Assert.Equal(exists, Exists(CreateTree(), line));

    [Fact]
    public void Command_lines_are_found_in_inline_code_code_blocks_and_pipes()
    {
        var markdown = """
            Run `graph inspect --input a.dot` first; the graph tool answers.

            ```bash
            graph run components --input a.dot --json
            cat a.dot | graph view --input - --output a.html
            ```
            """;

        Assert.Equal(
            ["graph inspect --input a.dot", "graph run components --input a.dot --json", "graph view --input - --output a.html"],
            GraphCommandLines(markdown));
    }

    /// <summary>The <c>graph</c> command lines of a page: in inline code, at the start of a line, and after a pipe.</summary>
    internal static IReadOnlyList<string> GraphCommandLines(string markdown) =>
    [
        .. CommandLinePattern().Matches(markdown.ReplaceLineEndings("\n"))
            .OrderBy(match => match.Index)
            .Select(match => match.Groups["line"].Value.Trim()),
    ];

    /// <summary>
    /// Whether a command line names an existing command: the first word after <c>graph</c> must be a root command
    /// (or an option), and under a command with subcommands, such as <c>run</c> and <c>generate</c>, the next word that
    /// is not an option or a <c>&lt;placeholder&gt;</c> must be one of them.
    /// </summary>
    internal static bool Exists(Command root, string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1);
        Command command = root;
        foreach (var word in words)
        {
            if (word.StartsWith('-') || word.StartsWith('@') || word.StartsWith('<') || command.Subcommands.Count == 0)
            {
                return true;
            }

            if (command.Subcommands.FirstOrDefault(subcommand => subcommand.Name == word) is not { } next)
            {
                return false;
            }

            command = next;
        }

        return true;
    }

    private static RootCommand CreateTree() =>
        GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser());

    private static string ReadDocs(string page) =>
        File.ReadAllText(Path.Combine(LlmsTxtTests.FindDocs(), page)).ReplaceLineEndings("\n");

    [GeneratedRegex(@"`(?<line>graph [^`\n]+)`|^[ \t]*(?<line>graph [^\n|`]+)|\|[ \t]*(?<line>graph [^\n|`]+)", RegexOptions.Multiline)]
    private static partial Regex CommandLinePattern();
}
