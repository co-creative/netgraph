# agent-docs Specification

## Purpose
TBD - created by archiving change add-agent-docs. Update Purpose after archive.
## Requirements
### Requirement: llms.txt index
The site builder SHALL write `llms.txt` at the site root, starting with `# <site title>`, then `> <site description>`,
then, for each `docs/site.json` section in order, `## <section title>` followed by one line per listed page:
`- [<page title>](<absolute URL of the page's Markdown copy>): <summary>`. The summary SHALL be the page's front
matter `description` when it has one, else its first paragraph, as plain text and truncated to 200 characters at a
word boundary. Unlisted pages and external links SHALL
be left out.

After the sections, `llms.txt` SHALL hold an `## Optional` section listing every DOT file in the `sampleFolder` of
`docs/site.json` with its absolute URL and a description taken from the file's leading `//` comment (or its file name
when there is none).

#### Scenario: Section and page lines
- **WHEN** the site is built
- **THEN** `llms.txt` contains a heading for every section in `site.json`, and a line for `CLI.md` whose link
  ends in `CLI.md` and whose summary is the page's first paragraph

### Requirement: llms-full.txt bundle
The site builder SHALL write `llms-full.txt` holding every listed page's Markdown, in navigation order, each preceded
by a line `# <page title>` and a line with its URL, with relative links rewritten to absolute site URLs (links to
pages lead to their HTML pages).

#### Scenario: Links rewritten
- **WHEN** a page links `SHORTEST_PATHS.md#dijkstra`
- **THEN** the bundle contains the absolute URL of that page with the `#dijkstra` anchor

### Requirement: Markdown copies
For every page, listed or unlisted, the site SHALL publish its Markdown source next to its HTML, with relative links rewritten to
the published Markdown copies. The site's broken-link check SHALL cover these links.

#### Scenario: Fetch clean text
- **WHEN** an agent fetches `<site>/CLI.md`
- **THEN** it receives the page's Markdown and not HTML

### Requirement: Agent guide
`docs/AI_AGENTS.md` SHALL be listed in `docs/site.json`. It SHALL explain when to call the `graph` tool and when to
write C#, the JSON contract with links to the schemas, and every agent-facing feature that has shipped at the time of
writing (`questions` and `solve`, `--verify`, `view --overlay`, `graph mcp`, with a link to `docs/MCP.md`, which
SHALL give the configuration for Claude Code and VS Code). Its C# blocks SHALL compile under `DocumentationSnippetTests`, and its CLI examples SHALL use commands that
exist.

#### Scenario: Only shipped features
- **WHEN** the guide is published before `graph mcp` exists
- **THEN** it contains no `graph mcp` instructions, and `docs/ROADMAP.md` describes the server as planned

### Requirement: Agent skill file
`docs/agent-skill/SKILL.md` SHALL be published as a downloadable file through the Markdown copies. It SHALL match
an `unlisted` pattern in `docs/site.json` (`agent-skill/*`), so that it is neither in the navigation nor in
`llms.txt`, and it SHALL contain no ```csharp blocks, so that `DocumentationSnippetTests` has nothing to compile in
it. It SHALL start with YAML front matter holding
`name` and `description`, then state the loop (choose a question, solve or run with `--json`, check `verification`,
offer a view) and the commands it uses. A test SHALL check that every `graph` command named in it exists.

#### Scenario: Skill names real commands
- **WHEN** the skill mentions `graph solve`
- **THEN** the skill test passes only if `solve` is a registered command

