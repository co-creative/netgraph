## Why

Agents learn a library from what they can fetch. The site is HTML with navigation chrome. There is no `llms.txt`
index, no plain-text bundle of the docs, and no page that tells an agent (or the person setting it up) how to use
Net.Code.Graph: which command to call, how to read the JSON, how to check a result, how to connect the MCP server. An
agent that doesn't know this writes its own Dijkstra, and gets the edge cases wrong. The other agent-support changes
build the capabilities; this one makes them findable.

## What Changes

- **`llms.txt` and `llms-full.txt`:**
  - The site builder writes `/llms.txt`, following the llms.txt convention: the site title, its description, then
    each `site.json` section as a heading with its pages as links (to the Markdown source) and a one-line summary
    taken from the page's first paragraph.
  - It writes `/llms-full.txt` with every listed page's Markdown concatenated in navigation order.
  - It also publishes each listed page's Markdown next to its HTML (`page.md`), so that agents can fetch clean text.
- **Agent guide:** a new page, `docs/AI_AGENTS.md` ("Using Net.Code.Graph with coding agents"), covering:
  - when to call the tool and when to write C#;
  - the JSON contract and its schemas;
  - `questions` and `solve`;
  - `--verify` and certificates;
  - `view --overlay` for the human check;
  - registering `graph mcp` in Claude Code (`.mcp.json`) and VS Code (`.vscode/mcp.json`);
  - a short prompt that sets the loop.
- **Agent skill:** `docs/agent-skill/SKILL.md` (unlisted in `site.json`, published raw through the Markdown
  copies), a downloadable skill (front matter with name and description, then the
  loop and the commands) that people can drop into `.claude/skills/` or `.github/skills/`. The guide links it.
- **Package READMEs:** the tool's package README gets a short "For coding agents" section that links the guide.
- **Landing page:** one line under the CLI install path that links the guide.

**Public API:** unchanged. **CLI:** unchanged. **Site:** new outputs (`llms.txt`, `llms-full.txt`, `*.md` copies),
one new page and a downloadable file. **Playground:** unchanged. **Non-breaking.**

**QuikGraph divergence:** none.

**Non-goals:** an MCP documentation server; embeddings or a vector index; a hosted chat assistant; translations.

## Capabilities

### New Capabilities

- `agent-docs`: the machine-readable site outputs (`llms.txt`, `llms-full.txt`, Markdown copies), the agent guide
  and the agent skill.

### Modified Capabilities

(none)

## Impact

- `src/Net.Code.Graph.Site`: `LlmsTxtWriter` and the Markdown copies in `SiteBuilder`, plus tests.
- Docs: `docs/AI_AGENTS.md` (new, listed in `docs/site.json`), `docs/agent-skill/SKILL.md` (published as a file),
  `docs/index.md` link, `docs/README.md` index, `docs/ACRONYMS.md` (MCP, LLM), the tool package README, release notes.
- Site size: `llms-full.txt` is about the size of the Markdown sources, and the Markdown copies double the text
  payload. Both are acceptable for a docs site.

## Order

`llms.txt`, `llms-full.txt` and the Markdown copies have no dependencies and can land first. The guide's sections on
`solve`, `--verify`, overlays and `graph mcp` are written when those changes land. Until then the guide covers what
exists (the JSON contract) and leaves the rest out, so it never describes features that don't exist yet.
