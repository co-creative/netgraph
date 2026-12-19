## ADDED Requirements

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
graphml|dot|gml) or as a `path`. Giving both, or neither, SHALL be an input error. A graph, usage or algorithm error
SHALL be returned as a tool result with `isError` true and the CLI's JSON error payload, not as a protocol error.

#### Scenario: Solve with inline DOT
- **WHEN** a client calls `solve` with question `order` and graph `digraph { a -> b; b -> c }`
- **THEN** the result's `choice.algorithm` is `"topological-sort"` and `result.order` is `["a","b","c"]`, equal to
  `graph solve order --input - --json` on the same text

#### Scenario: Error as tool result
- **WHEN** a client calls `run` with algorithm `shortest-path` and a target that is not a vertex
- **THEN** the tool result has `isError` true and `error.code` `"usage-error"` with a hint

### Requirement: Independent verify tool
The `verify` tool SHALL take a graph and a result payload previously returned by `run` or `solve` (with its options),
rebuild the certificate from the payload's `certificate` field (present when the payload
was produced with `verify`), ignoring the payload's own `verification`, check it against the graph with the library's checkers, and return
the `verification` object. A payload without a checker SHALL be an input error that lists the supported commands.

#### Scenario: Second agent checks the first
- **WHEN** `verify` is called with a graph and a `run shortest-path` payload whose distances have been altered
- **THEN** `verification.valid` is false and the violations name the edge whose constraint fails

### Requirement: Confined file access
The server SHALL resolve every path against `--root` (default: the current directory) and SHALL refuse a path that
resolves outside it, including through `..` or a symbolic link, without reading it. Without `--allow-write` it SHALL
write no file. With it, `view` SHALL not overwrite an existing file unless its `force` argument is true.

#### Scenario: Path outside the root
- **WHEN** `inspect` is called with path `../../secrets/graph.dot`
- **THEN** the call fails stating the path is outside the root, and nothing is read

### Requirement: Limits and cancellation
A graph with more vertices than `--max-vertices` (default 100,000) SHALL be rejected before any algorithm runs. A call
that runs longer than `--timeout` (default 30 seconds) SHALL be cancelled and SHALL return an error result stating
the limit. A client cancellation SHALL cancel the call's token.

#### Scenario: Timeout
- **WHEN** a `run` call exceeds the timeout
- **THEN** it returns `isError` true with `error.code` `"runtime-error"` and a message naming the timeout

### Requirement: Resources and prompt
The server SHALL expose as resources the CLI reference, the question catalogue, the JSON schemas and the "Checking
results" page, and SHALL expose a prompt `analyze-graph` that describes the loop: choose a question, solve, read the
reasons, check the verification, show the view.

#### Scenario: Catalogue resource
- **WHEN** a client reads the catalogue resource
- **THEN** it receives the content of `docs/questions.json`
