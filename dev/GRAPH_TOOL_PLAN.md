# `graph` Console Tool Plan

## Purpose
Define an implementation plan for a first-party .NET console tool named `graph` that helps users visualize, transform, and run algorithms on graph data, with GraphML, DOT, and GML input support.

Phase status: the baseline plan in this document has been implemented, and the command surface has expanded with additional `run` scenarios.

## Scope
1. Deliver a `dotnet` CLI tool project in this repository.
2. Support GraphML, DOT, and GML visualization and conversion workflows.
3. Support algorithm scenarios on input graphs.
4. Keep behavior deterministic and script-friendly (stable output and exit codes).

## Non-Goals (Initial Version)
1. No interactive GUI.
2. No layout engine implementation in core library.
3. No broad importer set beyond GraphML, DOT, and GML in the first slice.
4. No attempt to expose every library algorithm in the first tool release.

## Command Surface (Implemented)
1. `graph render`
   - Input: GraphML, DOT, or GML file.
   - Output: DOT, SVG, or PNG.
   - Behavior:
     - Reads GraphML via `Net.Code.Graph` serializer.
     - Emits DOT via `Net.Code.Graph.Graphviz`.
     - For `svg`/`png`, shells out to local Graphviz `dot` executable.
2. `graph convert`
   - Input: GraphML, DOT, or GML.
   - Output: DOT.
   - Behavior:
     - GraphML/DOT/GML -> DOT is supported.
     - DOT/GML -> GraphML deferred unless robust parsers/writers are added.
3. `graph inspect`
   - Input: GraphML, DOT, or GML.
   - Output: Summary counts (`vertices`, `edges`, `isDirected`) in text or JSON.
4. `graph run shortest-path`
   - Input: GraphML, DOT, or GML file + source/target vertex ids.
   - Output: Path result in text or JSON (`distance`, `vertices`, `edges`, `reachable`).
   - Behavior:
     - Supports `--algorithm dijkstra|bellman-ford|astar` (`dijkstra` default).
     - Reads edge weight from a configured GraphML edge data key (default: `weight`).
     - Returns stable non-zero exit code when source/target is unknown, graph is malformed, or weights are invalid.
5. `graph run traversal`
   - Input: GraphML, DOT, or GML file + start vertex id.
   - Output: Visit order in text or JSON.
   - Behavior:
     - Supports `--strategy bfs|dfs` (`bfs` default).
6. `graph run topological-sort`
   - Input: Directed GraphML, DOT, or GML file.
   - Output: Topological order and cycle diagnostics in text or JSON.
7. `graph run components`
   - Input: GraphML, DOT, or GML file.
   - Output: Weak or strong components in text or JSON.
   - Behavior:
     - Supports `--kind weak|strong` (`weak` default).
8. `graph run cut-vertices`
   - Input: GraphML, DOT, or GML file.
   - Output: Articulation points on undirected projection.
9. `graph run bridges`
   - Input: GraphML, DOT, or GML file.
   - Output: Bridge edges on undirected projection.
10. `graph run maximal-matching`
   - Input: GraphML, DOT, or GML file.
   - Output: Greedy maximal matching on undirected projection.
11. `graph run coloring`
   - Input: GraphML, DOT, or GML file.
   - Output: Deterministic greedy coloring on undirected projection.
12. `graph run resilience`
   - Input: GraphML, DOT, or GML file.
   - Output: Edge and vertex connectivity baselines on undirected projection.
13. `graph run pagerank`
   - Input: GraphML, DOT, or GML file.
   - Output: PageRank scores and convergence metadata.
14. `graph run centrality`
   - Input: GraphML, DOT, or GML file.
   - Output: Closeness and betweenness centrality metrics.

## Algorithm Scenarios (Implemented)
1. Route lookup
   - `graph run shortest-path --input city.graphml --source A --target B`
2. Explicit algorithm selection
   - `graph run shortest-path --algorithm bellman-ford --input weighted.graphml --source s --target t`
3. Custom weight key
   - `graph run shortest-path --input cost.graphml --weight-key travelTime --source X --target Y --json`
4. Unreachable target diagnostics
   - `graph run shortest-path --input disconnected.graphml --source A --target Z --json`
5. Traversal exploration
   - `graph run traversal --input dependency.dot --start WebApp --strategy bfs --json`
6. Structural diagnostics
   - `graph run topological-sort --input dependency.dot --json`
   - `graph run components --input graph.dot --kind strong --json`
7. Connectivity-critical nodes/edges
   - `graph run cut-vertices --input network.dot --json`
   - `graph run bridges --input network.dot --json`
8. Matching exploration
   - `graph run maximal-matching --input bipartite.dot --json`
9. Coloring and resilience diagnostics
   - `graph run coloring --input network.dot --json`
   - `graph run resilience --input network.dot --json`
10. Ranking and centrality analysis
   - `graph run pagerank --input influence.dot --json`
   - `graph run centrality --input influence.dot --json`

## UX and Reliability Rules
1. Deterministic output ordering for generated DOT and JSON.
2. Clear, non-zero exit codes for validation and runtime failures.
3. Error messages include actionable remediation (missing file, malformed GraphML, missing `dot` binary).
4. Cross-platform path handling for Windows/Linux/macOS.

## Technical Design
1. Project structure
   - New project: `src/Net.Code.Graph.Tool`.
   - Framework: `net11.0`.
   - Package type: executable + `PackAsTool=true` for `dotnet tool` support.
2. Dependencies
   - Reference `Net.Code.Graph`.
   - Reference `Net.Code.Graph.Graphviz`.
   - Use `Cocona` for command parsing and help output.
3. Internal modules
   - `Program.cs` (tool entrypoint)
   - `GraphCli.cs` (command wiring and runtime orchestration)
   - `GraphCli.InputParsers.cs` (GraphML/DOT/GML parsing)
   - `Infrastructure/` (console/process abstractions and implementations)
4. Validation model
   - Command-level options validation before file I/O.
   - Graph parsing validation with explicit exception mapping.
   - Algorithm precondition validation (weight/key availability, source/target existence).
5. Testability
   - Abstract process execution behind interface for `dot` invocation tests.
   - Snapshot-like string tests for DOT/text output.
   - JSON output contract tests.
   - Algorithm command fixtures with deterministic path expectations.

## Pragmatic TDD Execution Plan
1. Slice 1: scaffold tool + help output + root command tests.
2. Slice 2: `inspect` command with text and JSON output.
3. Slice 3: `render` GraphML -> DOT.
4. Slice 4: `render` GraphML -> SVG/PNG via `dot`.
5. Slice 5: `convert` GraphML -> DOT command.
6. Slice 6: `run shortest-path` command (Dijkstra first, then Bellman-Ford/A* options).
7. Slice 7: packaging/docs/CI smoke checks.

Each slice follows:
1. Write failing tests.
2. Implement minimum code to pass.
3. Refactor with tests green.
4. Run `dotnet build` and `dotnet test`.
5. Commit.

## Acceptance Criteria
1. Tool is invokable as `graph` after local `dotnet tool install --local`.
2. `graph inspect sample.graphml --json` returns valid deterministic JSON.
3. `graph render sample.graphml --format dot` generates deterministic DOT.
4. `graph render sample.graphml --format svg` works when Graphviz is installed and returns clear error when not.
5. Command docs include copy/paste examples and expected outputs.
6. `graph run shortest-path --input sample.graphml --source s --target t --json` returns deterministic JSON with reachability and path.

## Risks and Mitigations
1. Risk: Graphviz binary not installed.
   - Mitigation: preflight detection + clear install guidance.
2. Risk: DOT import complexity.
   - Mitigation: keep conversion one-way into DOT for now, track reverse conversion separately.
3. Risk: CLI API churn.
   - Mitigation: freeze command names/options in tests before broader rollout.
4. Risk: Ambiguous vertex/weight mapping from GraphML metadata.
   - Mitigation: define explicit defaults and override flags (`--vertex-key`, `--weight-key`) with strict validation.

## Future Extensions
1. `graph convert` DOT -> GraphML with parser integration.
2. Additional import/export formats (`gexf`, `json`).
3. Additional algorithm scenarios (`max-flow`, `minimum-spanning-tree`, `all-pairs-shortest-path`).
4. Layout option presets and style templates.
