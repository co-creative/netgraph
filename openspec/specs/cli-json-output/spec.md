# cli-json-output Specification

## Purpose
TBD - created by archiving change add-cli-json-contract. Update Purpose after archive.
## Requirements
### Requirement: Versioned JSON payloads
Every `graph` command that accepts `--json` SHALL write exactly one JSON object to stdout. The object SHALL contain a
`schemaVersion` integer (value `1` for this contract) and a `command` string naming the command, for example
`"run shortest-path"`. A payload field present in 1.0.0 SHALL keep its name, type and meaning.

#### Scenario: Existing fields are kept
- **WHEN** `graph run topological-sort --input dag.dot --json` runs on an acyclic graph
- **THEN** stdout is one JSON object with `schemaVersion` 1, `command` `"run topological-sort"`, `hasCycle` false,
  and `order` and `cycleVertices` as in 1.0.0

#### Scenario: Only JSON on stdout
- **WHEN** any command runs with `--json`
- **THEN** stdout parses as a single JSON object, and progress or diagnostic text goes only to stderr

### Requirement: Versioning policy
`schemaVersion` SHALL change only when a payload changes incompatibly (a field removed, renamed, retyped or given a
different meaning). Added fields SHALL NOT change it, and the committed schemas SHALL allow additional properties.
`GRAPH_CLI.md` SHALL state that consumers must ignore unknown fields.

#### Scenario: Field added
- **WHEN** a later change adds `verification` to a payload
- **THEN** `schemaVersion` stays 1 and payloads without `verification` still validate against the schema

### Requirement: JSON on every command
`inspect`, `render`, `view`, `convert`, `generate <kind>`, `schema` and every `run <algorithm>` command SHALL accept
`--json`. `generate` and `convert` SHALL return `format`, `text`, `vertexCount` and `edgeCount`. `render` and `view`
SHALL return the written `outputPath`, or the `url` for a live view.

#### Scenario: Generate as JSON
- **WHEN** `graph generate cycle --vertices 4 --json` runs
- **THEN** the payload has `format` `"dot"`, a `text` field holding the DOT source, `vertexCount` 4 and `edgeCount` 4

### Requirement: Published schemas
Each payload SHALL have a JSON Schema (draft 2020-12) committed as `docs/schemas/v1/<command-with-dashes>.json`.
`graph schema <command>` SHALL print the schema of that command's payload, and `graph schema --list` SHALL list the
commands that have one. The committed schema SHALL equal the schema generated from the payload type.

#### Scenario: Schema for a command
- **WHEN** `graph schema "run shortest-path"` runs
- **THEN** stdout is the JSON Schema whose properties include `schemaVersion`, `command`, `algorithm`, `source`,
  `target` and `reachable`

#### Scenario: Output matches schema
- **WHEN** the test suite runs every command with `--json` on its sample inputs
- **THEN** each payload validates against its command's committed schema

### Requirement: JSON errors
With `--json`, a failing command SHALL write to stdout an object with `schemaVersion`, `command` and `error`.
`error` SHALL hold `code` (kebab-case: `usage-error`, `io-error`, `graph-parse-error`, `algorithm-error`,
`dependency-missing`, `runtime-error`), `exitCode` (the process exit code), `message`, and `hint`, a sentence naming
the next step, or null. A parse error SHALL add `location` with `line` and `column` when the reader knows them. The
plain message SHALL still be written to stderr, and the exit code SHALL be the same as without `--json`.

#### Scenario: Unknown vertex
- **WHEN** `graph run shortest-path --input g.dot --source A --target Z --json` runs and `Z` is not a vertex
- **THEN** stdout holds `error.code` `"algorithm-error"`, `error.exitCode` 4 (the 1.0.0 exit code for a vertex the
  graph lacks), a message naming `Z`, and a hint that `graph run components --input g.dot --json` lists every vertex
  id; the process exits with 4

#### Scenario: Command-line error
- **WHEN** `graph run shortest-path --input g.dot --source A --json` runs without the required `--target`
- **THEN** stdout holds `error.code` `"usage-error"` and `error.exitCode` 1, with a hint naming
  `graph run shortest-path --help`; an unknown option gives `error.exitCode` 129, as its exit code is

#### Scenario: Parse error location
- **WHEN** a DOT file has a syntax error on line 3 and a command runs on it with `--json`
- **THEN** `error.code` is `"graph-parse-error"`, `error.exitCode` is 3, and `error.location.line` is 3

### Requirement: Graph input from stdin
Every command that reads a graph SHALL accept `--input -` and then read the graph from stdin. A
`--input-format graphml|dot|gml|json|edge-list` option SHALL force the input format. Without it the format SHALL be
detected from the content.

#### Scenario: Piped DOT
- **WHEN** `echo "digraph { a -> b }" | graph run topological-sort --input - --json` runs
- **THEN** the payload has `order` `["a","b"]`

#### Scenario: Piped edge list
- **WHEN** a CSV edge list with the header `source,target` and the row `a,b` is piped to
  `graph run topological-sort --input - --input-format edge-list --json`
- **THEN** the payload has `order` `["a","b"]`

#### Scenario: Undetectable content
- **WHEN** stdin holds text whose format can't be detected and `--input-format` is not given
- **THEN** the command fails with `usage-error` and a hint to pass `--input-format`

### Requirement: Edge references
A payload field added after 1.0.0 that refers to an edge SHALL use an object with `source`, `target` and `index`,
where `index` is the edge's zero-based position in the input file's edge list. This keeps parallel edges distinct.
Fields that existed in 1.0.0 SHALL keep their shape.

#### Scenario: Parallel edges
- **WHEN** the input has two edges from a to b and a new payload field refers to the second one
- **THEN** the reference is `{ "source": "a", "target": "b", "index": 1 }`

### Requirement: Deterministic JSON
For the same input and options, a command's JSON payload SHALL be byte-identical between runs. Maps SHALL be written
with keys sorted by ordinal comparison, and arrays SHALL keep the library's deterministic order.

#### Scenario: Repeated run
- **WHEN** `graph run pagerank --input g.dot --json` runs twice
- **THEN** both outputs are byte-identical

