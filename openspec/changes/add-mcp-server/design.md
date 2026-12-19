## Context

The `graph` tool is a Cocona app whose commands, after `add-cli-json-contract`, produce source-generated payload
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
binds Cocona options to that function and prints the record, and the MCP handler binds tool arguments to it and
returns the record. Equality between the CLI and MCP is then structural, and a contract test runs both paths on the
same inputs and compares the JSON.

### Text or path
Agents usually hold the graph in memory, so text input avoids temporary files. Paths serve files that already exist in
the workspace. Format detection reuses `GraphReader`.

### SDK or own JSON-RPC
Preferred: the official `ModelContextProtocol` SDK, pinned, if it is permissively licensed, managed-only and
`net11.0`-compatible, and if its dependency graph (hosting, logging) is acceptable for a global tool. Otherwise,
implement the small protocol subset over `System.Text.Json`. Task 1.1 decides, and the decision is recorded here.

### `verify` rebuilds from payloads
A payload produced with `verify` carries a `certificate` field with the evidence (distances and parent edges, order
or cycle, flow and cut, forest edges, matching and cover, coloring, mapping, bipartition), with edge references that
keep parallel edges distinct. `verify` maps that field back to the checker inputs. It does not trust the payload's own `verification` field. This is the piece
that lets one agent check another without re-running the algorithm.

### Limits
`--max-vertices` is checked after parsing, before any algorithm. `--timeout` links a `CancellationTokenSource` with
the client's cancellation. Algorithms that don't take a token run to completion, and the time limit is then enforced
when the call returns. This limitation is documented.

## Risks / Trade-offs

- [Protocol churn] → pin the SDK; contract tests over each tool's JSON.
- [Large payloads (all-pairs, PageRank on big graphs)] → the vertex limit, and the all-pairs cap from the CLI applies.
- [Shell-free access widens what an agent can read] → root confinement, refusal of links, and no write by default.

## Migration Plan

Additive.

## Open Questions

- Ship an `.mcp.json` example in the docs? Proposed: yes, in the agent guide (`add-agent-docs`).
