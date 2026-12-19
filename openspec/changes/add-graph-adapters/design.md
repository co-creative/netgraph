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

### Help text is not a compatibility surface
The 1.0.0 surface test compared descriptions too, so `graph --help` and `graph convert --help` would have kept saying
"GraphML, DOT and GML" after the tool learned JSON Graph Format and edge lists. Help text is read by people, not
parsed by scripts: a script depends on command and option names, aliases, types, defaults, required-ness and
arguments, and those stay frozen. Descriptions must be able to name new formats and behaviour, or every addition makes
the help wrong. So the `cli-command-surface` requirement now excludes descriptions, the surface test ignores them (and
a test proves that a changed description passes while a changed default still fails), and `CliSurface.1.0.0.json`
stays untouched as the record of 1.0.0. The user approved this on 2026-12-19. Alternative: regenerate the snapshot
for every description change, which would turn a frozen record into a moving one and hide real breaks in large diffs.

### CLI details settled during implementation
`--undirected` and `--vertices` only mean something for an edge list, so on any other input they are a usage error
rather than silently ignored. `run isomorphism` takes `--undirected` (applied to whichever of its two files is an edge
list, and an error only when neither is) but not `--vertices`, which could not say which file it belongs to. The
edge-list loss warning of `convert` and `import dotnet` goes to stderr in both text and `--json` mode, so the shared
`convert`/`generate` payload stays unchanged.

`import dotnet` adds `kind` `project` to project vertices, so project and package vertices can be told apart; a
missing project has only `kind`, `path` and `missing`. A reference whose path can't be resolved is named by its file
name and keeps the path as written. Conditional `ProjectReference` and `PackageReference` items are included, with a
warning that the condition was not evaluated, because dropping them would hide a possible dependency. Conditional
properties are reported only when the graph needs them (`TargetFramework(s)`, `OutputType`, `IsPackable`), so that the
many build-only conditions of real projects don't bury the warnings that matter. `VersionOverride` counts as the
item's own version. `OutputType` and `IsPackable` fall back to the SDK's default only where it is known
(`Microsoft.NET.Sdk` and `.Razor`: `Library`, packable; `.Web`, `.BlazorWebAssembly`, `.Worker`: `Exe`, packability
left out); for any other SDK the attribute is left out instead of guessed. Test projects are not packable, as
`Microsoft.NET.Test.Sdk` makes them. In text mode the graph goes to stdout and the warnings to stderr; with `--json`
the warnings are in the payload as `{ file, message }` objects.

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
