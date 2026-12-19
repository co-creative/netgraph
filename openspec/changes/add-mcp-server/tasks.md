## 1. Server

- [ ] 1.1 Check the MCP C# SDK licence, dependencies and `net11.0` support; choose the SDK or our own JSON-RPC and
  record the decision in `design.md`
- [ ] 1.2 Split each command into options → payload functions so that the CLI and MCP share them; CLI tests stay green
- [ ] 1.3 Tests: `graph mcp` handshake and tool listing over in-memory streams, stdout purity (`McpServerTests`);
  implement the command and the stdio transport

## 2. Tools

- [ ] 2.1 Tests: every tool's result equals the CLI's `--json` payload on the same inputs (`McpCliParityTests`);
  implement the handlers with text-or-path input
- [ ] 2.2 Tests: `verify` accepts genuine payloads and rejects altered ones (`McpVerifyTests`); implement the payload
  → certificate mapping
- [ ] 2.3 Tests: path confinement (`..`, links), write rules, `force` (`McpFileAccessTests`); implement
- [ ] 2.4 Tests: vertex limit, timeout, client cancellation (`McpLimitsTests`); implement

## 3. Resources and prompt

- [ ] 3.1 Tests: resources list and read, prompt text (`McpResourcesTests`); implement the resources (CLI reference,
  catalogue, schemas, checking results) and the `analyze-graph` prompt

## 4. Docs and finish

- [ ] 4.1 `GRAPH_CLI.md` (`mcp` and its options), release notes, `docs/ROADMAP.md` drops the MCP sentence. The agent
  guide is in `add-agent-docs`
- [ ] 4.2 Pack and install dry run: `graph mcp` starts from the installed tool
- [ ] 4.3 `dotnet build` and `dotnet test` green
