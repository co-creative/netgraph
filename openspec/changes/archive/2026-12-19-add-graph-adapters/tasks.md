## 1. JSON Graph Format

- [x] 1.1 Tests: read nodes, labels, metadata, edges, direction, missing node error, nested metadata as JSON text
  (`JsonGraphSerializerTests`); implement `GraphFormat.Json` reading
- [x] 1.2 Tests: write and round-trip from DOT, GraphML and GML, and detection by extension and content
  (`JsonGraphRoundTripTests`); implement writing and detection

## 2. Edge lists

- [x] 2.1 Tests: header rules, quoting, TSV, empty cells, short rows, line numbers in errors (`EdgeListReaderTests`);
  implement `GraphFormat.EdgeList` with its own span-based RFC 4180 reader
- [x] 2.2 Tests: vertex table, isolated vertices, unknown endpoint error, `directed: false`
  (`EdgeListVertexTableTests`); implement the overloads
- [x] 2.3 Tests: writer header order, quoting round trip, detection (`EdgeListWriterTests`); implement
- [x] 2.4 Randomized round-trip test across all five formats on generated graphs with attributes
  (`FormatRoundTripPropertyTests`)

## 3. CLI

- [x] 3.1 Tests: every graph-reading command accepts both formats, `--undirected`, `--vertices`, and `convert --to
  json|edge-list` with `--vertices-output` and the warning (`CliAdapterFormatTests`); implement
- [x] 3.2 Tests: `import dotnet` on fixture solutions (`.sln`, `.slnx`, project closure, name collisions, central
  versions, unresolved property, missing project) and on this repository's `Net.Code.Graph.slnx`
  (`CliImportDotnetTests`); implement the solution and project readers
- [x] 3.3 `import dotnet --json` payload and schema; `--to` formats
- [x] 3.4 Tests: a changed description passes the 1.0.0 surface comparison, a changed default, type, required-ness,
  alias or argument still fails (`CliSurfaceTests`); drop descriptions from the comparison, name the new formats in the
  descriptions of `graph`, `convert`, `view` and `run isomorphism`, and the `cli-command-surface` and
  `cli-json-output` delta specs

## 4. Playground, docs, finish

- [x] 4.1 Playground: detection of pasted JGF and edge lists, two samples, tests in the playground logic classes
  (`GraphPlaygroundTests`: pasted JGF is `graph.json` and pasted edge lists `graph.csv` or `graph.tsv` in downloads
  and commands, instead of `graph.dot`; `LlmsTxtTests`: samples of every format)
- [x] 4.2 `FILES.md` (both formats, with runnable C#), `GRAPH_CLI.md` ("Graphs from .NET solutions", with the
  evaluation-limits table and the build-order explanation), versioned `.json` and `.csv` samples, `PROBLEMS.md` row
  for project build order, release notes, `docs/ROADMAP.md`
- [x] 4.3 `dotnet build` and `dotnet test` green
