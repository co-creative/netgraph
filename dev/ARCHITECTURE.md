# Architecture

## Scope
This document defines the architecture for a modern .NET graph library

Current baseline:
- Runtime: `net11.0`
- Core library: `src/Net.Code.Graph`
- Optional packages: `src/Net.Code.Graph.Visualization` (interactive HTML view, with result overlays: `GraphOverlay` marks a result and its verdict on the page; the `graph` tool maps its `run` payloads to overlays in `GraphCli.Overlays.cs`), `src/Net.Code.Graph.Msagl` (layouts computed by MSAGL, ADR 0011)
- CLI tool: `src/Net.Code.Graph.Tool`, the `graph` command, built on System.CommandLine
- Tests: `src/Net.Code.Graph.UnitTests`

Primary inspiration is QuikGraph behavior, not QuikGraph internal structure.

Two projects build the website without being packages of their own: `src/Net.Code.Graph.Site`, the site builder, and `src/Net.Code.Graph.Playground`. The formats are read by the public `GraphReader` of the core package, which replaced the internal `src/Net.Code.Graph.Formats` project before 1.0.0. `src/Net.Code.Graph.Playground` is a Blazor WebAssembly app that runs the library in the browser on the documentation site; it reads text through the same `GraphReader` as `graph view`, so both agree on formats and weight defaults, and `.github/workflows/pages.yml` publishes it under `/playground/`.

The `graph` tool has one command tree. `GraphCommandLine` builds it, with one builder per command group (`Generate`, `Reachability`, `Trees`, `Cliques`, `Heuristics`, `Flows`, `View`), and every option is an explicit `Option<T>` with its name, default and description. Help, shell completion and the tests of the command surface read this tree; each action calls a `CommandRuntime` method in `GraphCli`, which does the work and returns the exit code. `GraphCli.RunAsync` parses the arguments, keeps the exit codes of 1.0.0 (129 for help and unknown options, 1 for other command-line errors) and links Ctrl+C with the caller's cancellation token. `CliSurface.1.0.0.json` in the unit tests is the frozen 1.0.0 surface: the tree must keep every command, option and default in it.

The question catalogue, `docs/questions.json`, is data that both the tool and the playground embed. Its model and loader (`QuestionCatalog`), the fact measurement (`GraphFacts`) and the selection rules (`AlgorithmAdvisor`) live in `src/Net.Code.Graph.Tool/Catalog/` and depend only on `Net.Code.Graph`. The playground compiles the same files as linked sources (`<Compile Include="..\Net.Code.Graph.Tool\Catalog\*.cs" Link=...>`), so both use one implementation and the browser app does not depend on the tool; a comment in both project files says so. Because the unit tests reference both assemblies, the playground reference carries `Aliases="PlaygroundApp"`, and tests of playground types name them through `extern alias PlaygroundApp`. `graph solve` runs the chosen `graph run` command line in the same process through the command tree, so its `result` is what that command line prints.

## Design Goals
1. Make common graph tasks easy to discover and use.
2. Keep a clear separation between graph data structures and algorithms.
3. Provide advanced control without forcing complexity on default usage.
4. Preserve correctness and predictable performance.
5. Enable gradual evolution from one package to multiple packages.

## Non-Goals
- Inspired by QuikGraph, but not aiming to be backward compatible
- Legacy target frameworks.
- Petri-style integrations.

## Architecture Overview
The library is layered:

1. `Abstractions`
Purpose: contracts and core model types.
Examples: edge and graph interfaces, directionality contracts.

2. `Structures`
Purpose: concrete in-memory graph implementations.
Examples: directed adjacency graph, undirected graph.

3. `Algorithms`
Purpose: graph algorithms implemented against abstractions.
Examples: traversal, shortest paths, topological sort, components, minimum spanning tree (MST).

4. `Serialization`
Purpose: import/export adapters that depend on abstractions, not concrete internals.

GraphML, DOT, GML, JSON Graph Format and CSV or TSV edge lists are read and written by the core package (ADR 0008; the last two since the `add-graph-adapters` change). Layout is not serialization: the optional `Net.Code.Graph.Msagl` package computes layouts with MSAGL and writes them as SVG.

5. `Facade`
Purpose: discoverable, task-oriented user entry points.
Examples: `Graph.CreateDirected<TVertex>()`, `graph.Algorithms()`.

Dependency direction is one-way:
- `Abstractions` <- `Structures`
- `Abstractions` <- `Algorithms`
- `Abstractions` <- `Serialization`
- `Facade` depends on all consumer-facing layers, but layers do not depend on `Facade`.

## Namespace Plan
Start in one project. The layers above are folders; the namespaces are:

- `Net.Code.Graph` (the edge and graph interfaces, the concrete graphs, facade entry points, every algorithm extension class, and the `Search` module for implicit graphs)
- `Net.Code.Graph.Algorithms.*` (result types per algorithm family)
- `Net.Code.Graph.Serialization`
- `Net.Code.Graph.Core` (internal: id-indexed storage, the adjacency snapshot and the algorithm kernels)

Everything a program names to build a graph and run an algorithm sits in the root namespace on purpose, so one `using Net.Code.Graph;` is enough (see ADR 0003 for the algorithms and [ADR 0006](decisions/0006-graph-types-in-the-root-namespace.md) for the graph types). Result types stay in `Algorithms.*`; callers usually reach them through `var`. If a package split is needed later, keep these namespaces stable and map each to a project.

## Core Engine
Each graph stores its vertices in insertion order and maps them to dense integer ids through one dictionary built with the graph's vertex comparer. Edges are stored in flat arrays with per-vertex linked adjacency chains, so adding an edge never allocates. On the first algorithm call the graph builds an immutable compressed-sparse-row `Topology` (offsets, neighbour ids, edge ids) and caches it until the next mutation. Algorithm kernels in `Core` run on that topology with integer ids and arrays only; the public extension methods translate vertices to ids at the boundary and wrap the kernel output in result objects. Graph implementations from outside the library still work: `Topology.Of` builds a snapshot from the public interfaces.

Removing a vertex or an edge marks it dead in place; the next read that needs dense ids compacts the store once, into new arrays and in insertion order, so lists and results obtained earlier are unaffected ([ADR 0005](decisions/0005-vertex-and-edge-removal.md)).

## Core Domain Model
### Vertices
- Generic vertex type parameter `TVertex`.
- `TVertex` equality is owned by the graph: an optional `IEqualityComparer<TVertex>` passed when the graph is created, exposed as `VertexComparer`. Algorithms take no comparer of their own.

### Edges
- Minimal `IEdge<TVertex>` with `Source` and `Target`.
- Optional weighted edge support through either:
  - dedicated weighted edge interface, or
  - algorithm options with weight selector function.

### Graph Interfaces
- Read-only directed/undirected graph contracts.
- Mutable directed/undirected graph contracts.
- Query operations for vertices/edges and adjacency.

### Concrete Structures
- Directed adjacency graph.
- Undirected graph.
- Internal representation based on dense integer ids, flat edge arrays and per-vertex adjacency chains (see Core Engine); the vertex comparer is fixed at creation.

## API Style
### Construction
- `Graph.CreateDirected<TVertex>(...)`
- `Graph.CreateUndirected<TVertex>(...)`
- `Graph.FromEdges(...)`

### Algorithm Access
Algorithms are extension methods on the read-only graph interfaces, for example `graph.ShortestPath(a, b, e => e.Weight)` and `graph.BreadthFirst(start)`. The facade groups the same algorithms for discovery: `graph.Algorithms().ShortestPath().Dijkstra(...)`.

### Results and Options
- Return result objects for major algorithms.
- Use options objects for advanced behavior.
- Keep simple overloads for default behavior.

## Algorithm Modules (Historical MVP Order)
1. Traversal
- Breadth-first search (BFS)
- Depth-first search (DFS)

2. Shortest Path
- Dijkstra
- A*
- Bellman-Ford

3. Structure Analysis
- Topological sort
- Connected components (weak/strong)

4. Spanning Trees
- Kruskal and/or Prim

Each algorithm should expose:
- A simple path for common usage.
- A configurable path (selectors, options, cancellation where relevant). Vertex identity always comes from the graph's `VertexComparer`.
- Deterministic behavior where ties occur (documented).

Current implementation has expanded beyond MVP to include additional families such as flow/min-cut, matching (including Hopcroft-Karp), all-pairs shortest paths, resilience metrics, coloring, ranking/centrality, and Eulerian analysis.

## Error Handling and Contracts
- Validate public inputs aggressively (`ArgumentNullException`, argument checks).
- Fail fast for invalid graph states where algorithm preconditions are violated.
- Document algorithm preconditions (for example DAG requirement for topological sort).

## Performance Strategy
- Keep big-O characteristics explicit in docs ([`docs/COMPLEXITY.md`](../docs/COMPLEXITY.md)).
- Index arrays by vertex id in kernels; hash vertices only at the API boundary.
- Pass weight selectors and heuristics as generic struct parameters so loops are specialized.
- No recursion in algorithms.
- Back every speed claim with a BenchmarkDotNet report in `docs/benchmarks/` ([`docs/PERFORMANCE.md`](../docs/PERFORMANCE.md)).

## Testing Architecture
Test categories in `src/Net.Code.Graph.UnitTests`:
- `Structures`: mutation/query/invariant behavior.
- `Algorithms`: correctness on representative graphs and edge cases.
- `Contracts`: behavior parity tests inspired by QuikGraph.
- `Ergonomics`: tests for key user workflows and API defaults.

- `Oracles`: frozen copies of replaced implementations, compared against the current ones on randomized multigraphs with four vertex kinds (differential tests).
- `Contracts/PublicApiApprovalTests`: the approved public API baseline.

Benchmarks live in `src/Net.Code.Graph.Benchmarks` and compare against QuikGraph.

## Suggested Folder Layout (single project phase)
- `src/Net.Code.Graph/Abstractions/`
- `src/Net.Code.Graph/Structures/`
- `src/Net.Code.Graph/Algorithms/`
- `src/Net.Code.Graph/Serialization/`
- `src/Net.Code.Graph/Facade/`
- `src/Net.Code.Graph/Core/`
- `src/Net.Code.Graph/Search/`

- `src/Net.Code.Graph.UnitTests/Structures/`
- `src/Net.Code.Graph.UnitTests/Algorithms/`
- `src/Net.Code.Graph.UnitTests/Contracts/`
- `src/Net.Code.Graph.UnitTests/Ergonomics/`

## Milestones
1. Define and ship abstractions + directed/undirected structures.
2. Deliver BFS/DFS with facade APIs and tests.
3. Deliver Dijkstra/A*/Bellman-Ford with result objects and tests.
4. Deliver topological sort + components + MST.
5. Add GraphML serialization.
6. Harden docs, CI, and API governance.

## Decision Log Practice
When architecture decisions have tradeoffs, capture a short ADR in `dev/decisions/` with:
- Context
- Decision
- Consequences
