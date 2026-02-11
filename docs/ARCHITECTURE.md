# Architecture

## Scope
This document defines the architecture for a modern .NET graph library

Current baseline:
- Runtime: `net10.0`
- Core library: `src/Net.Code.Graph`
- Optional packages: `src/Net.Code.Graph.Graphviz`, `src/Net.Code.Graph.Msagl`
- CLI tool: `src/Net.Code.Graph.Tool`
- Tests: `src/Net.Code.Graph.UnitTests`

Primary inspiration is QuikGraph behavior, not QuikGraph internal structure.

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

Current implementation includes GraphML in core plus optional Graphviz and MSAGL-boundary packages.

5. `Facade`
Purpose: discoverable, task-oriented user entry points.
Examples: `Graph.CreateDirected<TVertex>()`, `graph.Algorithms()`.

Dependency direction is one-way:
- `Abstractions` <- `Structures`
- `Abstractions` <- `Algorithms`
- `Abstractions` <- `Serialization`
- `Facade` depends on all consumer-facing layers, but layers do not depend on `Facade`.

## Namespace Plan
Start in one project with internal folder/namespace boundaries:

- `Net.Code.Graph.Abstractions`
- `Net.Code.Graph.Structures`
- `Net.Code.Graph.Algorithms`
- `Net.Code.Graph.Serialization`
- `Net.Code.Graph` (public facade entry points)

If package split is needed later, keep these namespaces stable and map each to a project.

## Core Domain Model
### Vertices
- Generic vertex type parameter `TVertex`.
- `TVertex` equality via comparer supplied by graph implementations/options.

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
- Internal representation based on adjacency sets/dictionaries with configurable comparers.

## API Style
### Construction
- `Graph.CreateDirected<TVertex>(...)`
- `Graph.CreateUndirected<TVertex>(...)`
- `Graph.FromEdges(...)`

### Algorithm Access
Use a discoverable facade rather than many disconnected static helpers:
- `graph.Algorithms().Traversal().BreadthFirst(...)`
- `graph.Algorithms().ShortestPath().Dijkstra(...)`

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
- A configurable path (comparers, selectors, observers, cancellation where relevant).
- Deterministic behavior where ties occur (documented).

Current implementation has expanded beyond MVP to include additional families such as flow/min-cut, matching (including Hopcroft-Karp), all-pairs shortest paths, resilience metrics, coloring, ranking/centrality, and Eulerian analysis.

## Error Handling and Contracts
- Validate public inputs aggressively (`ArgumentNullException`, argument checks).
- Fail fast for invalid graph states where algorithm preconditions are violated.
- Document algorithm preconditions (for example DAG requirement for topological sort).

## Performance Strategy
- Keep big-O characteristics explicit in docs.
- Prefer single-pass enumerations in hot paths.
- Avoid hidden allocations in tight loops where practical.
- Keep data structure choice explicit and benchmark-driven.

## Testing Architecture
Test categories in `src/Net.Code.Graph.UnitTests`:
- `Structures`: mutation/query/invariant behavior.
- `Algorithms`: correctness on representative graphs and edge cases.
- `Contracts`: behavior parity tests inspired by QuikGraph.
- `Ergonomics`: tests for key user workflows and API defaults.

Future:
- Add benchmark project for algorithm performance regressions.
- Add API approval tests to manage intentional breaking changes.

## Suggested Folder Layout (single project phase)
- `src/Net.Code.Graph/Abstractions/`
- `src/Net.Code.Graph/Structures/`
- `src/Net.Code.Graph/Algorithms/`
- `src/Net.Code.Graph/Serialization/`
- `src/Net.Code.Graph/Facade/`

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
When architecture decisions have tradeoffs, capture a short ADR in `docs/decisions/` with:
- Context
- Decision
- Consequences
