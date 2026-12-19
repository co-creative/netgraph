## Why

Agents drive the `graph` tool through its JSON output, and today that output is only half a contract. `--json`
exists on `inspect` and the `run` commands, but each payload is an ad-hoc class with no version and no published
shape. Errors are always plain text on stderr. `generate`, `convert`, `render` and `view` have no JSON at all. The
tool can't read a graph from stdin, so an agent that builds a graph in memory has to write a temporary file first. Every
later agent feature (certificates in the output, the problem catalogue, the MCP server) needs one stable, versioned
and documented output shape, so this change comes first.

## What Changes

- **Versioned payloads, additive.** Every `--json` payload gains two top-level fields: `schemaVersion` (starts at
  `1`) and `command` (for example `"run shortest-path"`). Existing fields keep their names, types and meaning, so
  scripts such as `graph run topological-sort --json | jq -e '.hasCycle == false'` keep working.
- **Published schemas.** Each command's payload has a JSON Schema, committed under `docs/schemas/v1/` and published
  on the site. `graph schema <command>` prints it. The schemas are generated from the payload types, and a test
  fails when a payload type and its committed schema drift apart.
- **JSON errors.** With `--json`, a failure writes an error payload to stdout: `schemaVersion`, `command` and
  `error` (`code`, `exitCode`, `message`, `hint`, and optionally `location` for parse errors). The plain message
  still goes to stderr, and exit codes are unchanged.
- **`--json` on every command.** `generate` and `convert` return the produced text with its format and size.
  `render` and `view` return the written path, or the URL for a live view.
- **stdin input.** `--input -` reads the graph from stdin. A new `--input-format graphml|dot|gml` option forces
  the format wherever content detection is not enough.
- **Edge references.** New fields that refer to an edge use `{ source, target, index }`, where `index` is the
  edge's position in the input file, so that parallel edges stay distinct. Later changes rely on this for overlays
  and certificates.
- **Deterministic output.** Arrays keep the library's deterministic order, and maps are written sorted by key
  (ordinal).

**Public library API:** unchanged. **CLI surface:** new `schema` command, new `--input-format` option, `--json`
added to `generate`, `convert`, `render` and `view`, and new fields in existing payloads. **Non-breaking.**

**QuikGraph divergence:** none (CLI only).

**Non-goals:** an envelope that moves existing fields under `result` (that would break 1.0 consumers and wait for
2.0); NDJSON streaming; a new graph input format; changing human-readable output.

## Capabilities

### New Capabilities

- `cli-json-output`: the versioned JSON payload contract, schemas, JSON errors, stdin input and deterministic
  ordering for every `graph` command.

### Modified Capabilities

(none)

## Impact

- `src/Net.Code.Graph.Tool`:
  - one output helper replaces the per-command `JsonSerializer.Serialize` calls;
  - payload classes move out of `GraphCli.cs` into `Json/`, with a source-generated `JsonSerializerContext`;
  - `ExecuteCommon` writes JSON errors, and the inline try/catch blocks fold into it;
  - `LoadGraph` accepts `-` and `--input-format`.
- `src/Net.Code.Graph/Serialization`: none (`GraphReader.Read(text, GraphFormat)` already exists).
- Docs: `docs/GRAPH_CLI.md` (JSON contract section, stdin, `schema`), `docs/schemas/v1/*.json`, the site builder already copies non-Markdown files
  under `docs/`, so the schemas are published without changes to the builder, release notes.
- Site and playground: none besides publishing the schema files.
- Dependencies: none (`System.Text.Json.Schema.JsonSchemaExporter` is in the framework).

## Order

Depends on `migrate-cli-to-system-commandline`, whose command tree is what the schemas and the `--json` coverage
test enumerate. `add-result-certificates`, `add-cli-algorithm-coverage`,
`add-problem-catalog`, `add-result-overlays` and `add-mcp-server` build on it.
