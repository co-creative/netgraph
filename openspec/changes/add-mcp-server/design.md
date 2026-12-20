## Context

The `graph` tool is a System.CommandLine app whose commands, after `add-cli-json-contract`, produce source-generated payload
records through one output path. MCP is JSON-RPC over stdio with tools, resources and prompts. netpdf's
`add-agent-tools` change made the same choices for its CLI (server in the CLI, read-only default, root confinement),
and this design follows it so the two tools behave alike for agents.

## Goals / Non-Goals

**Goals:** one discoverable agent interface with results identical to the CLI's JSON; safe by default; bounded cost
per call; no MCP dependency in the library packages.

**Non-Goals:** remote transport, sessions, model calls.

## Decisions

### In the tool, not the library
The core and visualization packages stay free of protocol dependencies. One `dotnet tool install` gives humans the CLI
and agents the server.

### Handlers run the CLI in-process (changed during implementation)
The plan was to split each command into a function from typed options to a payload record and to call that from both
the CLI and MCP (task 1.2). The implementation does something simpler that gives the same guarantee with less code
churn: each tool turns its arguments into the command line of the matching command, adds `--json`, and runs it
through `GraphCli.RunAsync` in the same process, with a captured console instead of the process's standard streams.
The structured content of the result is the JSON that the command printed. `graph solve` already ran `graph run`
this way, so the path was proven. Equality with the CLI is then true by construction for every option and every error,
including the hints, and a new CLI option is available to agents without touching the server. The parity tests still
run both paths on the same inputs and compare the JSON.

The trade-off is that a tool call parses a command line it could have skipped; next to reading a graph, that cost is
noise. The tool's own checks come first, so that nothing unchecked reaches the command: the path is confined to the
root, the vertex count is measured, and the options of `run` and `generate` are checked against the command tree
(an unknown one is a usage error whose hint lists the command's options). Options that would read or write files on
their own (`--output`, `--vertices`, `--view`, `--live` and the like) are not offered as tool options.

### Text or path
Agents usually hold the graph in memory, so text input avoids temporary files: it reaches the command as standard
input (`--input -`). Paths serve files that already exist in the workspace and are passed as full paths after the
root check, so that error messages and `solve`'s `runCommand` name the file as the CLI would. `convert` reads a path
through standard input too, because the CLI would otherwise be free to write next to the input. Format detection
reuses `GraphReader`; `format` takes the five formats of `--input-format`.

### SDK: `ModelContextProtocol.Core` 2.5.0 (decided)
Checked on NuGet (2026-12-19): `ModelContextProtocol` and `ModelContextProtocol.Core` 2.5.0 are Apache-2.0, ship a
`net11.0` build, and are maintained by the MCP project with Microsoft. `.Core` depends only on
`Microsoft.Extensions.AI.Abstractions` and `Microsoft.Extensions.Logging.Abstractions` (both MIT, managed). The full
`ModelContextProtocol` package adds the Generic Host and caching abstractions, which the tool doesn't need once
Cocona is gone. So the tool references `.Core` only, pinned, and creates the server over the stdio transport
directly, without a host. Tools, resources and prompts are registered from the command tree, so the MCP tool list
can't drift from the CLI. Writing our own JSON-RPC was the alternative. It is rejected now that a permissive,
`net11.0`, low-dependency SDK exists, because protocol revisions (structured content, cancellation, resource
templates) would become our maintenance burden.

### `verify` rebuilds from payloads, and is a CLI command too
A payload produced with `verify` carries a `certificate` field with the evidence (distances and parent edges, order
or cycle, flow and cut, forest edges, matching and cover, coloring, bipartition, all-pairs first edges), with edge
references that keep parallel edges distinct. `verify` maps that field back to the library's result types and calls
their `Verify` methods. It does not trust the payload's own `verification` field, nor its answer: for a shortest path
it also checks the reported distance and path against the certificate. This is the piece that lets one agent check
another without re-running the algorithm.

Every tool mirrors a CLI command, so `verify` became one: `graph verify --input <graph> --payload <result.json>`,
with `--weight-key` and `--capacity-key` for the options the run used. Its JSON payload is `{verifiedCommand,
verification}` and has a published schema (`verify.json`). A person or a script without an MCP host checks a saved
result the same way.

Rebuilding a result needs the result types' constructors, which are internal. The library grants
`InternalsVisibleTo` to the tool instead of making them public: a public constructor would let any caller build a
result that never came from an algorithm, which the 1.x API should not offer, and the public API stays unchanged.

The checkable payloads are those of `run shortest-path`, `all-pairs`, `topological-sort`, `components`,
`maximal-matching`, `bipartite-matching`, `coloring`, `bipartite`, `max-flow` and `spanning-tree`. `isomorphism` and
`assignment` are left out: their input is not one graph (two graphs; a cost matrix), so the tool's one-graph input
can't carry it. Their `--verify` on `run` keeps working. A payload of another command is a usage error whose hint
lists the checkable ones.

A `solve` payload has no `certificate`: `solve` checks its run and reports only the `verification`, and its JSON
contract (`CliSolveTests`) keeps it that way. `verify` on a `solve` payload is a usage error whose hint says to run
the command in its `choice.runCommand` with `--verify` and check that payload. Adding the certificate to `solve`'s
`result` is additive and can follow if agents need it.

### Limits
`--max-vertices` is checked after parsing, before any algorithm: the tool reads the graph once to count its vertices,
and `generate` estimates the size from its options before generating. `--timeout` links a `CancellationTokenSource`
with the client's cancellation and passes its token to the command. When the limit passes, the call returns at once
with a `runtime-error` that names the limit, even when the algorithm does not take a token; such an algorithm then
finishes in the background and its result is dropped. A client cancellation is a protocol cancellation, not an error
result.

### Errors keep the CLI's codes
An error is a tool result with `isError` true and the CLI's error payload, with the same code and hint. A vertex that
is not in the graph is therefore an `algorithm-error` (exit code 4), as it is on the command line, not a usage error
as an early draft of the spec said. Errors of the server itself, such as an unknown tool name or resource, are
protocol errors.

### Writing only through `view`
`view` is the only tool that writes. It is listed only with `--allow-write`, writes under the root, refuses an
existing file unless `force` is true, and never opens a browser. Its overlays arrive as JSON objects and are written to
temporary files for the command, which deletes them afterwards; nothing else is written. `convert` and `generate`
return text and never write.

### Repository dogfooding (decided)
The repository ships its own `.mcp.json` that runs the server from source
(`dotnet run --project src/Net.Code.Graph.Tool -- mcp --root .`), so agents working on this repository use the
graph engine on the docs' sample graphs. The agent guide shows the installed-tool form.

## Risks / Trade-offs

- [Protocol churn] → pin the SDK; contract tests over each tool's JSON.
- [Large payloads (all-pairs, PageRank on big graphs)] → the vertex limit, and the all-pairs cap from the CLI applies.
- [Shell-free access widens what an agent can read] → root confinement, refusal of links, and no write by default.

## Migration Plan

Additive.

## Open Questions

(none)
