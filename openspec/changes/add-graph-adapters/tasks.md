## 1. JSON Graph Format

- [x] 1.1 Tests: read nodes, labels, metadata, edges, direction, missing node error, nested metadata as JSON text
  (`JsonGraphSerializerTests`); implement `GraphFormat.Json` reading
- [x] 1.2 Tests: write and round-trip from DOT, GraphML and GML, and detection by extension and content
  (`JsonGraphRoundTripTests`); implement writing and detection

## 2. Edge lists

- [ ] 2.1 Tests: header rules, quoting, TSV, empty cells, short rows, line numbers in errors (`EdgeListReaderTests`);
  implement `GraphFormat.EdgeList` with its own span-based RFC 4180 reader
- [ ] 2.2 Tests: vertex table, isolated vertices, unknown endpoint error, `directed: false`
  (`EdgeListVertexTableTests`); implement the overloads
- [ ] 2.3 Tests: writer header order, quoting round trip, detection (`EdgeListWriterTests`); implement
- [ ] 2.4 Randomized round-trip test across all five formats on generated graphs with attributes
  (`FormatRoundTripPropertyTests`)

## 3. CLI

- [ ] 3.1 Tests: every graph-reading command accepts both formats, `--undirected`, `--vertices`, and `convert --to
  json|edge-list` with `--vertices-output` and the warning (`CliAdapterFormatTests`); implement
- [ ] 3.2 Tests: `import dotnet` on fixture solutions (`.sln`, `.slnx`, project closure, name collisions, central
  versions, unresolved property, missing project) and on this repository's `Net.Code.Graph.slnx`
  (`CliImportDotnetTests`); implement the solution and project readers
- [ ] 3.3 `import dotnet --json` payload and schema; `--to` formats

## 4. Playground, docs, finish

- [ ] 4.1 Playground: detection of pasted JGF and edge lists, two samples, tests in the playground logic classes
- [ ] 4.2 `FILES.md` (both formats, with runnable C#), `GRAPH_CLI.md` ("Graphs from .NET solutions", with the
  evaluation-limits table and the build-order explanation), versioned `.json` and `.csv` samples, `PROBLEMS.md` row
  for project build order, release notes, `docs/ROADMAP.md`
- [ ] 4.3 `dotnet build` and `dotnet test` green
