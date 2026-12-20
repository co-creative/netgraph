# mcp-server Specification

## Purpose
TBD - created by archiving change add-mcp-server. Update Purpose after archive.

## Requirements

### Requirement: MCP server over stdio
`graph mcp [--root <dir>] [--allow-write] [--max-vertices <n>] [--timeout <seconds>]` SHALL run a Model Context
Protocol server over stdin and stdout until stdin closes. It SHALL write nothing to stdout except protocol messages,
and logs only to stderr. It SHALL list its tools with JSON input schemas and descriptions that say when to use each
tool.

#### Scenario: Tools listed
- **WHEN** a client connects and lists tools
- **THEN** the list contains `questions`, `inspect`, `solve`, `run`, `verify`, `convert`, `generate` and `schema`,
  each with an input schema, and contains `view` only when `--allow-write` is given

### Requirement: Tools mirror the CLI
Each tool SHALL return as structured content the same JSON payload that the corresponding CLI command prints with
`--json`, for the same input and options. A graph SHALL be given as `graph` text (with optional `format`
graphml|dot|gml|json|edge-list) or as a `path`. Giving both, or neither, SHALL be an input error. A graph, usage or algorithm error
SHALL be returned as a tool result with `isError` true and the CLI's JSON error payload, not as a protocol error.

#### Scenario: Solve with inline DOT
- **WHEN** a client calls `solve` with question `order` and graph `digraph { a -> b; b -> c }`
- **THEN** the result's `choice.algorithm` is `"topological-sort"` and `result.order` is `["a","b","c"]`, equal to
  `graph solve order --input - --json` on the same text

#### Scenario: Error as tool result
- **WHEN** a client calls `run` with algorithm `shortest-path` and a target that is not a vertex
- **THEN** the tool result has `isError` true and `error.code` `"algorithm-error"` with a hint, as `graph run
  shortest-path --json` reports it

### Requirement: Independent verify tool
The `verify` tool and the `graph verify --input <graph> --payload <file>` command SHALL take a graph and a result
payload previously returned by `run` with `verify` (with the weight and capacity keys the run used), rebuild the
result from the payload's `certificate` field, ignoring the payload's own `verification`, check it against the graph
with the library's checkers, and return `verifiedCommand` and the `verification` object. The payloads of `run
shortest-path`, `all-pairs`, `topological-sort`, `components`, `maximal-matching`, `bipartite-matching`, `coloring`,
`bipartite`, `max-flow` and `spanning-tree` SHALL be checkable. A payload of another command SHALL be a usage error
whose hint lists them, and a `solve` payload SHALL be a usage error whose hint points at `choice.runCommand`.

#### Scenario: Second agent checks the first
- **WHEN** `verify` is called with a graph and a `run shortest-path` payload whose distances have been altered
- **THEN** `verification.valid` is false and the violations name the edge whose constraint fails

#### Scenario: Unaltered payload
- **WHEN** `verify` is called with the graph and the unaltered payload of `run max-flow --verify`
- **THEN** `verification.valid` is true and `verifiedCommand` is `"run max-flow"`

#### Scenario: Payload without a checker
- **WHEN** `verify` is called with a `run pagerank` payload
- **THEN** the result is a usage error whose hint lists the checkable commands

### Requirement: Confined file access
The server SHALL resolve every path against `--root` (default: the current directory) and SHALL refuse a path that
resolves outside it, including through `..` or a symbolic link, without reading it. Without `--allow-write` it SHALL
write no file. With it, `view` SHALL not overwrite an existing file unless its `force` argument is true.

#### Scenario: Path outside the root
- **WHEN** `inspect` is called with path `../../secrets/graph.dot`
- **THEN** the call fails stating the path is outside the root, and nothing is read

#### Scenario: Read-only by default
- **WHEN** the server runs without `--allow-write`
- **THEN** it lists no `view` tool, and no tool writes a file

### Requirement: Limits and cancellation
A graph with more vertices than `--max-vertices` (default 100,000) SHALL be rejected before any algorithm runs. A call
that runs longer than `--timeout` (default 30 seconds) SHALL be cancelled and SHALL return an error result stating
the limit. A client cancellation SHALL cancel the call's token.

#### Scenario: Timeout
- **WHEN** a `run` call exceeds the timeout
- **THEN** it returns `isError` true with `error.code` `"runtime-error"` and a message naming the timeout

#### Scenario: Too many vertices
- **WHEN** `inspect` is called on a graph with more vertices than `--max-vertices`
- **THEN** it returns `isError` true with a message naming the vertex count and the limit

### Requirement: Resources and prompt
The server SHALL expose as resources the CLI reference, the question catalogue, the JSON schemas and the "Checking
results" page, and SHALL expose a prompt `analyze-graph` that describes the loop: choose a question, solve, read the
reasons, check the verification, show the view.

#### Scenario: Catalogue resource
- **WHEN** a client reads the catalogue resource
- **THEN** it receives the content of `docs/questions.json`
