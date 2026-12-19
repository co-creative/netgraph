## Why

An agent can already drive the `graph` tool through a shell. Each step costs a process start and a round trip, though,
and the agent first has to read help text to find out what the tool can do. The Model Context Protocol (MCP) is the
interface agent hosts (Claude Code, VS Code Copilot, Codex and others) use for local tools: they discover the tools
with typed inputs, call them with JSON and get JSON back. Once the JSON contract, certificates, catalogue and overlays
exist, an MCP server is a thin layer over them, and it gives agents one direct, discoverable and safe interface to
the whole engine.

## What Changes

- **`graph mcp`:** a new command that runs an MCP server over stdio until stdin closes, with logs only on stderr.
- **Tools.** Each tool mirrors a CLI command, and its result equals that command's JSON payload:
  - `questions` (the catalogue);
  - `inspect` (summary and facts);
  - `solve` (question in, choice with reasons, result and verification out);
  - `run` (one algorithm by name with its options, and `verify`);
  - `verify` (checks a result payload against a graph, so a second agent can check the first one's work);
  - `convert` and `generate` (graph text out);
  - `schema`;
  - `view`, which writes an HTML view with optional overlays. It is available only with `--allow-write`.

  Graph input is either `graph` text (with an optional `format`) or a `path`.
- **Resources and a prompt:**
  - Resources: the CLI reference, the question catalogue, the JSON schemas, and the "Checking results" page.
  - A prompt, `analyze-graph`: pick a question from the catalogue, `solve`, read the reasons, check the verification,
    and give the human the view.
- **Safety and limits:**
  - File access is confined to `--root` (default: the current directory), and paths outside it, including through
    `..` or links, are refused.
  - Nothing is written without `--allow-write`, and even then an existing file is never overwritten unless the tool's
    `force` argument is true.
  - `--max-vertices` (default 100,000) and `--timeout` (default 30 s) bound each call. Cancellation from the client
    stops algorithms that accept a `CancellationToken`.
- **Docs:** the agent guide (in `add-agent-docs`) shows how to register the server in Claude Code and VS Code.

**Public library API:** unchanged; only the tool gets the MCP dependency. **CLI:** one new command (`mcp`).
**Non-breaking.**

**QuikGraph divergence:** none.

**Non-goals:**
- an HTTP or remote server, or authentication;
- a hosted service;
- calling a language model from the tool;
- a long-running in-memory graph session (graphs are passed per call; this may follow if agents need it).

## Capabilities

### New Capabilities

- `mcp-server`: the `graph mcp` command, its tools, resources and prompt, file-access rules and limits.

### Modified Capabilities

(none)

## Impact

- `src/Net.Code.Graph.Tool`: `Mcp/` (server setup and tool handlers that call the same command implementations as
  the CLI and return the same payload records), and the `mcp` command.
- **Dependency:** the official MCP C# SDK (`ModelContextProtocol` on NuGet), in the tool only. It must be
  permissively licensed, managed-only and compatible with `net11.0` (task 1.1). Fallback: a minimal stdio JSON-RPC
  implementation of the subset used (`initialize`, `tools/list`, `tools/call`, `resources/list`, `resources/read`,
  `prompts/list`, `prompts/get`, `notifications/cancelled`).
- Docs: `GRAPH_CLI.md` (`mcp`), the agent guide, release notes.
- Package size: the SDK and its dependencies are added to the tool package only.

## Order

Depends on `add-cli-json-contract` and `add-problem-catalog`. It uses `add-result-certificates` (`verify`, the
`verify` option), `add-cli-algorithm-coverage` (more algorithms for `run`) and `add-result-overlays` (`view` with
overlays). Tools for changes that haven't landed yet are left out until they do.
