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

- [x] 3.1 Guide and skill: `questions` and `solve` (after `add-problem-catalog`)
- [x] 3.2 Guide and skill: `--verify` and certificates (after `add-result-certificates`)
- [ ] 3.3 Guide and skill: `view --overlay` and `--view` (after `add-result-overlays`)
- Moved: the `graph mcp` section of the guide and skill (was 3.4) is now task 4.1c of `add-mcp-server`, which was
  deferred on 2026-12-19, so that this change can be archived without it. Until then the guide leaves `graph mcp` out
  and `docs/ROADMAP.md` lists the server as planned, as the spec's scenario says.

## 4. Finish

- [ ] 4.1 `dotnet build` and `dotnet test` green, site build passes its link check
