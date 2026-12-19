## Context

`src/Net.Code.Graph.Site` builds `docs/` into HTML with Markdig. It writes pages, `views/*.html`, assets,
`search.json`, `404.html` and `.nojekyll`. Navigation comes from `docs/site.json` (sections of pages plus unlisted
patterns), and the build fails on unlisted pages and broken links or anchors. `DocumentationSnippetTests` compiles
every ```csharp block.

## Goals / Non-Goals

**Goals:** make the docs fetchable as clean text; give agents and the people who configure them one guide; ship a
reusable skill.

**Non-Goals:** search APIs, embeddings, a docs MCP server.

## Decisions

### Follow the llms.txt convention
The format (H1 title, blockquote summary, H2 sections of `- [title](url): note` links) is what agent tools look for.
Generating it from `site.json` keeps it in step with navigation automatically. Alternative: a hand-written
`docs/llms.txt`. Rejected because it would drift.

### Markdown copies instead of an API
Static `.md` files next to the HTML are the cheapest clean-text source and work with any fetch tool. Links in the
copies are rewritten to `.md` copies so an agent can follow them. The existing link checker runs over them.

### Summaries from the first paragraph
`AGENTS.md` requires every page to open with a direct introduction (paragraph-first style), so the first paragraph
is a good summary. Truncating at 200 characters keeps `llms.txt` scannable.

### The guide grows with the features
The guide must never describe a command that doesn't exist. Each later agent-support change adds its section, and
the skill test and snippet tests fail on stale commands. Until a feature ships, `ROADMAP.md` carries it in plain
language.

### Skill as a docs file, not a package
A single `SKILL.md` works in Claude Code, Copilot and Codex skill folders. Packaging it (for example as an APM
package) can follow if there is demand.

Complexity: one pass over the listed pages. `llms-full.txt` is O(total Markdown size).

### Samples in `llms.txt` (decided)
`llms.txt` ends with an `## Optional` section (the llms.txt convention for secondary material) that lists every
sample graph in `site.json`'s `sampleFolder` (`graph-theory/dot/*.dot`) with its raw URL and a one-line description
taken from its leading `//` comment. With these, an agent has ready-made inputs for every chapter's question and can
try `graph solve` on them without writing a graph first. `llms-full.txt` doesn't include the samples. They are
fetched on demand.

### Settled while implementing the site outputs
- A page whose front matter has a `description` (the landing page, which opens with raw HTML) uses it as its summary;
  every other page uses its first paragraph.
- `llms-full.txt` makes relative links absolute to the HTML pages (`SHORTEST_PATHS.html#dijkstra`), since the bundle is
  read away from the site; `llms.txt` and the Markdown copies point at the `.md` copies.
- The samples are the `*.dot` files of the sample folder; the PNG pictures next to them are left out.
- With a leading `//` comment the playground could no longer read the samples, because `GraphReader.DetectFormat`
  sniffed the first word only. It now skips the `//` and `/* */` comments a DOT text opens with. That is a fix for any
  DOT input that starts with a comment, not a change of behaviour for valid input that was detected before.
- Live graph blocks find their playground sample by text. A block that copies a sample without its leading comment
  still opens that sample (`?sample=`), so the HTML pages are unchanged.

### Settled while writing the guide and the skill
- The guide is listed in the "Command line and views" section as "Coding agents", and the landing page links it from
  the paragraph that introduces the site's parts: the landing page has no separate CLI install block to put it under.
- Until `solve` and certificates ship, the skill states the loop that exists: get the graph into a file the tool reads,
  choose the command, run it with `--json`, check the exit code and act on `error.hint`, report the fields the answer
  rests on, and offer `graph view`. The spec's loop (choose a question, `solve`, check `verification`) replaces it
  when those land (tasks 3.1 and 3.2).
- The skill links the site with absolute URLs, since it is copied into other repositories; the guide links it by its
  absolute `.md` URL, so that the link downloads the raw file instead of its HTML page.
- `AgentSkillTests` checks the `graph` command lines of both the skill and the guide: the first word must be a root
  command and, under `run` and `generate`, the next word a subcommand, so `graph solve` and `graph run max-flow` fail
  until they exist.

### Settled while adding certificates
- The skill's loop adds `--verify` where the command supports it and a separate step that checks
  `verification.valid`, because a failed certificate leaves the exit code at 0. The skill lists the supported commands, and
  because the usage error that `--verify` gives on other `run` commands names them too, it tells the agent to drop
  the option and run again when the list falls behind. `solve` still replaces the "choose the command" step when task 3.1 lands.
- The guide's example of an invalid certificate is an A* run with an overestimating heuristic, the one case the tool
  can produce from a real input: a `path-cost` violation with exit code 0.
- The shipped formats options (`--undirected`, `--vertices`, `--input-format json|edge-list`) and `graph import
  dotnet` are named in both files in one sentence each.

### Settled while adding questions and solve
- The skill's loop is the spec's loop again: get the graph into a file, choose a question with `graph questions`,
  answer it with `graph solve <key> --json`, check the exit code, check `verification` (which is `null` when the
  chosen command has no checker), report the answer with the choice's first reason and `runCommand`, and offer a view.
  `graph run` with `--verify` stays as the path for a specific algorithm or a question the catalogue doesn't have.
- The guide's `solve` example is a matching on a graph with a triangle, read from standard input: it shows a choice
  that depends on a measured fact (`isBipartite`), a rejected candidate with its reason and a `feasible` claim.
- Both files list the twelve commands that support `--verify`, including `max-flow`, `spanning-tree`,
  `bipartite-matching`, `all-pairs` and `assignment`.

## Risks / Trade-offs

- [The first paragraph of some page is a poor summary] → the test lists the generated summaries in a snapshot, so a
  reviewer sees them, and pages can be improved where needed.
- [Duplicate content harming search engines] → the `.md` copies get no HTML and aren't linked from the HTML pages
  except through `llms.txt`.

## Migration Plan

Additive.

## Open Questions

(none)
