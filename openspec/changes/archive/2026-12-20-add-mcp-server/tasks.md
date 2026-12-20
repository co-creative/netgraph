## 1. Server

- [x] 1.1 Reference `ModelContextProtocol.Core` 2.5.0, pinned; confirm the dependency tree in the package (no host,
  no native code) with a test over the tool's `deps.json` (`ToolDependencyTests`)
- [x] 1.2 Share the command implementations between the CLI and MCP; CLI tests stay green. Done by running the
  CLI's commands in-process instead of splitting them (see design.md, "Handlers run the CLI in-process")
- [x] 1.3 Tests: `graph mcp` handshake and tool listing over in-memory streams, stdout purity (`McpServerTests`);
  implement the command and the stdio transport

## 2. Tools

- [x] 2.1 Tests: every tool's result equals the CLI's `--json` payload on the same inputs (`McpCliParityTests`);
  implement the handlers with text-or-path input
- [x] 2.2 Tests: `verify` accepts genuine payloads and rejects altered ones (`McpVerifyTests`); implement the payload
  → certificate mapping, and the `graph verify` command with its schema (`docs/schemas/v1/verify.json`)
- [x] 2.3 Tests: path confinement (`..`, links), write rules, `force` (`McpFileAccessTests`); implement
- [x] 2.4 Tests: vertex limit, timeout, client cancellation (`McpLimitsTests`); implement

## 3. Resources and prompt

- [x] 3.1 Tests: resources list and read, prompt text (`McpResourcesTests`); implement the resources (CLI reference,
  catalogue, schemas, checking results) and the `analyze-graph` prompt

## 4. Docs and finish

- [x] 4.1 `GRAPH_CLI.md` (`mcp` and its options), release notes, `docs/ROADMAP.md` drops the MCP sentence
- [x] 4.1b Root `.mcp.json` running the server from source, with a test that it parses and names an existing
  command (`RepositoryMcpConfigTests`). Maintainer decision (2026-12-19): the committed file lists both the `graph`
  server and the `roslynk` server (`dnx Roslynk --yes -- stdio`) that the maintainer's local `.mcp.json` already has
- [x] 4.1c Agent guide (`docs/AI_AGENTS.md`) and skill (`docs/agent-skill/SKILL.md`): `graph mcp`, Claude Code
  `.mcp.json` and VS Code `.vscode/mcp.json` examples, `MCP` in `docs/ACRONYMS.md` if missing; `AgentSkillTests` green
  (moved here from `add-agent-docs` when this change was deferred)
- [x] 4.2 Pack and install dry run: `graph mcp` starts from the installed tool
- [x] 4.3 `dotnet build` and `dotnet test` green
