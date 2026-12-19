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

### Handlers call the command implementations
Each command's logic is split into a function from typed options to a payload record (or an error payload). The CLI
binds parsed options to that function and prints the record, and the MCP handler binds tool arguments to it and
returns the record. Equality between the CLI and MCP is then structural, and a contract test runs both paths on the
same inputs and compares the JSON.

### Text or path
Agents usually hold the graph in memory, so text input avoids temporary files. Paths serve files that already exist in
the workspace. Format detection reuses `GraphReader`.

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

### `verify` rebuilds from payloads
A payload produced with `verify` carries a `certificate` field with the evidence (distances and parent edges, order
or cycle, flow and cut, forest edges, matching and cover, coloring, mapping, bipartition), with edge references that
keep parallel edges distinct. `verify` maps that field back to the checker inputs. It does not trust the payload's own `verification` field. This is the piece
that lets one agent check another without re-running the algorithm.

### Limits
`--max-vertices` is checked after parsing, before any algorithm. `--timeout` links a `CancellationTokenSource` with
the client's cancellation. Algorithms that don't take a token run to completion, and the time limit is then enforced
when the call returns. This limitation is documented.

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
