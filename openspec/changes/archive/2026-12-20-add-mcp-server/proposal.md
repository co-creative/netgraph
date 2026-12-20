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

- **`graph verify`:** the CLI command behind the `verify` tool, which checks a saved result payload against its graph.

**Public library API:** unchanged; only the tool gets the MCP dependency. The library grants `InternalsVisibleTo`
to the tool so that `verify` can rebuild results from payloads. **CLI:** two new commands (`mcp`, `verify`).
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

- `src/Net.Code.Graph.Tool`: `Mcp/` (server setup and tool handlers that run the CLI's commands in-process and
  return their JSON payloads), and the `mcp` and `verify` commands.
- **Dependency:** `ModelContextProtocol.Core` 2.5.0 (Apache-2.0, `net11.0`, depending only on two MIT
  `Microsoft.Extensions` abstractions), in the tool only, pinned. No Generic Host.
- Repository: `.mcp.json` at the root runs the server from source for agents working on this repository.
- Docs: `GRAPH_CLI.md` (`mcp`, `verify`), `CHECKING_RESULTS.md`, the agent guide and skill, release notes.
- Package size: the SDK and its dependencies are added to the tool package only.

## Order

Last of the engine changes. Depends on `add-cli-json-contract`, `add-result-certificates`,
`add-cli-algorithm-coverage`, `add-problem-catalog` and `add-result-overlays`, because its tools wrap all of them. Depends on `migrate-cli-to-system-commandline` for the command tree that the tool list is built
from.
