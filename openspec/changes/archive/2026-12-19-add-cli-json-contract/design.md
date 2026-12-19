## Context

After `migrate-cli-to-system-commandline`, `GraphCommandLine` builds every command as a System.CommandLine
`Command`. The JSON commands serialize private `*CommandResult`
classes (and one anonymous object in `inspect`) with a shared reflection-based `JsonOptions` (camelCase, indented).
`ExecuteCommon` maps exception types to exit codes 0–6 and writes plain messages to stderr. Some commands repeat
that try/catch inline. `docs/GRAPH_CLI.md` already presents `--json | jq` as a pipeline building block, so current
payloads are part of the 1.0 surface.

## Goals / Non-Goals

**Goals:** one output path for every command; a version and a published shape for every payload; machine-readable
errors with a next step; graph input from stdin; no break for 1.0 consumers.

**Non-Goals:** a response envelope; streaming; new input formats; changing exit codes or human-readable output.

## Decisions

### Additive fields instead of an envelope
An envelope (`{ schemaVersion, result: {...} }`) reads cleaner, but it moves every field and breaks every existing
`jq` filter, which needs a major version. Adding `schemaVersion` and `command` next to the existing fields is
additive. Later changes add their fields (`verification`, `explanation`) at the top level too. A future 2.0 can move
to an envelope with `schemaVersion: 2`.

### Schemas generated from types, committed, drift-tested
`JsonSchemaExporter.GetJsonSchemaAsNode` (in the framework) produces the schema from the source-generated
`JsonTypeInfo`. The committed files are the reviewable contract. A test regenerates them and compares, and an
environment variable lets a maintainer rewrite them on purpose. Alternative: hand-written schemas. Rejected because
they drift without anyone noticing.

### Source-generated serialization
One `GraphCliJsonContext : JsonSerializerContext` with camelCase and indented output. It removes reflection, keeps
the tool trimmable, and is the input for schema generation. Payload classes become `internal sealed record`s under
`Json/`, with field names unchanged.

### Errors as data with a hint
The two private exception types, plus the library's argument and invalid-operation exceptions, map to `code` and
`exitCode`. Hints are written where the tool knows the fix: unknown vertex → `graph inspect`, negative weight with
Dijkstra → `--algorithm bellman-ford`, cycle in a DAG-only algorithm → `graph run topological-sort` to find it,
undetectable stdin → `--input-format`. Unknown failures get `hint: null` rather than a guess.

### Measured exit codes win over the first draft
A vertex the graph lacks exits with 4 in 1.0.0 (`algorithm-error`), not 1, so the scenario was corrected: exit codes
don't change. `graph inspect` doesn't list vertices, so the hint names `graph run components --json`, which lists
every vertex id and, unlike `convert`, writes no file. Failures that 1.0.0 did not catch in most commands (the library's `ArgumentException` and
`InvalidOperationException`, which shortest-path, k-shortest-paths and traversal already mapped to 4) now map to
`algorithm-error` everywhere instead of escaping as an unhandled exception. With `--json`, a command line that does not
parse also writes an error payload (`usage-error`, with the exit code it already had: 1, or 129 for an unknown option).

### Parse locations from the readers as they are
The readers don't expose a location as data. The tool takes it from what they do give: the line and column of the
`XmlException` inside a GraphML error, the `line N` an edge-list error names, and the character `position N` a DOT
error names, converted to a line and column against the text it read. A DOT error without a position (an unclosed
brace) has no `location`. Changing the readers to carry a location belongs to the library, not this change.

### stdin and format
`LoadGraph` treats `-` as stdin and reads it to the end (graphs are small enough to buffer; the readers need the
whole text). `--input-format` (named so it does not clash with `render --format`) maps to `GraphFormat` and calls `GraphReader.Read(text, format)`. The extension-then-content
detection stays as the default for files.

Complexity: output is O(size of payload). Maps are sorted once at serialization, O(k log k) for k keys.

### Decided while implementing
- `EdgeReference` and the lookup from an edge to its position in the file exist for later fields; no 1.0.0 field gains
  `index`. Normalised undirected edges (`bridges`, `maximal-matching`) and edges a closure adds have no single input
  position, and the 1.0.0 shapes stay as they were.
- One schema file per command path, so the eleven `generate` kinds each have a file with the same shape, plus
  `error.json` for the error payload and `schema.json` for `graph schema --json`. `graph schema` generates the schema
  at run time; the drift test ties it to the committed file.
- Maps are `ImmutableSortedDictionary` with an ordinal comparer, so the schema still says "object of numbers" (a
  custom converter would export as "any value"). The only 1.0.0 map that was not already sorted is
  `run isomorphism`'s `mapping`.
- Reading standard input there is no file name to derive an output from: `render` and `view` require `--output`, and
  `convert` without `--output` prints the converted text, as `generate` does.

### Versioning policy (decided)
`schemaVersion` changes only on a breaking change to a payload: a field removed, renamed, retyped or given a different
meaning. Adding a field is allowed within a version, so the schemas don't set `additionalProperties: false`, and
consumers must ignore fields they don't know. Within the 1.x package line `schemaVersion` stays 1. A 2 comes only with
a major package version, and then the tool keeps answering `--schema-version 1` for one major version so scripts can
move at their own pace.

## Risks / Trade-offs

- [Accidental field change while moving payload classes] → snapshot tests on current output for every command,
  written before the move (task 1.1).
- [Schema exporter output changes between framework versions] → schemas are regenerated with the pinned SDK, and
  drift fails CI where it can be reviewed.
- [Hints go stale] → each hint has a test that asserts the hinted command actually exists.

## Migration Plan

Additive. Release notes describe the new fields and commands, and `GRAPH_CLI.md` documents the contract and the
promise that 1.x only adds fields.

## Open Questions

(none)
