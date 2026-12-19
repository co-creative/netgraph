## Context

`GraphReader` and `GraphWriter` are public and work on `GraphDocument` (string vertex ids, attribute dictionaries,
directed or undirected). Formats live in `src/Net.Code.Graph/Serialization` (`Dot/`, `Gml/`, `GraphMl/`), and
detection goes by extension first and content second. Decision 0008 placed formats in the main package for 1.0. The
playground reads graphs through the same readers.

## Goals / Non-Goals

**Goals:** read the data formats agents and exports produce; one command from a .NET solution to an analysable graph;
no new package dependencies.

**Non-Goals:** MSBuild evaluation, other ecosystems, streaming, JGF hypergraphs.

## Decisions

### JGF v2 as the JSON format
JSON Graph Format is the only JSON graph format with a published schema and some adoption. Inventing our own would be
easier to map and harder for anyone else to produce. The mapping keeps JGF's `metadata` as attributes and stores
nested values as JSON text, because `GraphDocument` attributes are strings. That loses nothing that round-trips
through our own writer. Alternatives: Cytoscape.js JSON or the NetworkX node-link format. Possible later as
additional readers, but JGF is the neutral choice for 1.x.

### Edge lists with mandatory headers
Headerless CSVs force guessing which column is what. Requiring `source` and `target` headers makes every file
self-describing, and the error tells the user exactly what to rename. The vertex table covers isolated vertices and
vertex attributes, which a single edge table can't represent.

### Directedness for edge lists
A table can't say whether it is directed. The default is directed (dependency, flow and route data usually is), and
`directed: false` in the library or `--undirected` in the CLI switches it. A `#directed=false` header comment was
rejected: it is non-standard, and spreadsheets strip it.

### `import dotnet` reads XML, not MSBuild
Referencing MSBuild (`Microsoft.Build`, MSBuildLocator) would tie the tool to an installed SDK and add a heavy
dependency to a global tool. Reading the project XML covers the large majority of real solutions: SDK-style projects
with literal paths and central package versions. Whatever can't be resolved is reported as a warning, never guessed,
so the output is trustworthy as far as it goes. The `.slnx` reader is a few lines of XML, and the `.sln` reader parses
`Project(...) = "name", "path", "{guid}"` lines and skips solution folders.

### Build order explained, not inverted
Edges point from referencing to referenced (A depends on B), which is the natural reading. A topological order
therefore lists dependents first, and the build order is its reverse. The docs say so, and `graph solve order`'s reason
text states the edge direction. An `--edges dependency|build` option on `import` was considered and rejected: one
direction, documented, beats two.

Complexity: all readers are O(input). Import is O(projects + references), plus one file read per project and per props
file on the way up.

## Risks / Trade-offs

- [Exhaustive `switch` over `GraphFormat` in user code gets a new warning] → named in the release notes. Adding enum
  members is additive by the framework design guidelines.
- [XML import misses MSBuild logic] → warnings, a "what is and isn't evaluated" table in the docs, and `missing`
  vertices instead of dropped references.
- [CSV dialects (semicolons in some locales)] → comma and tab only, and the error message for a one-column header
  suggests that the file may use semicolons.

## Migration Plan

Additive.

## Open Questions

(none)
