## 1. Site outputs

- [x] 1.1 Tests: `llms.txt` structure, summaries and truncation, unlisted pages left out (`LlmsTxtTests`, with a
  snapshot of the summaries); implement `LlmsTxtWriter`
- [x] 1.1b Tests: `## Optional` lists every sample with its URL and comment (`LlmsTxtTests.Samples`); implement;
  add a leading `//` comment to samples that lack one
- [x] 1.2 Tests: `llms-full.txt` order and rewritten links (`LlmsFullTxtTests`); implement
- [x] 1.3 Tests: Markdown copies published with rewritten links, covered by the link checker
  (`MarkdownCopyTests`); implement in `SiteBuilder`

## 2. Guide and skill

- [x] 2.1 `docs/AI_AGENTS.md` covering what has shipped (JSON contract and schemas first), listed in `site.json`,
  linked from `index.md` and `README.md`; acronyms in `ACRONYMS.md`
- [x] 2.2 `docs/agent-skill/SKILL.md` with the `agent-skill/*` unlisted pattern, a test that its raw copy is
  published, and a test that every `graph` command it names exists (`AgentSkillTests`)
- [x] 2.3 Tool package README "For coding agents" section; release notes; `docs/ROADMAP.md` drops the `llms.txt`
  and guide sentence

## 3. Later sections (one per landed change)

- [ ] 3.1 Guide and skill: `questions` and `solve` (after `add-problem-catalog`)
- [ ] 3.2 Guide and skill: `--verify` and certificates (after `add-result-certificates`)
- [ ] 3.3 Guide and skill: `view --overlay` and `--view` (after `add-result-overlays`)
- [ ] 3.4 Guide and skill: `graph mcp`, Claude Code `.mcp.json` and VS Code `.vscode/mcp.json` examples (after
  `add-mcp-server`)

## 4. Finish

- [ ] 4.1 `dotnet build` and `dotnet test` green, site build passes its link check
