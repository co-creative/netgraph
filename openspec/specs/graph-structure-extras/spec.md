# graph-structure-extras Specification

## Purpose
Condensing components, merging the paths through hidden vertices, and covering a graph with trails.

## Requirements

### Requirement: Condensation by kind
`Condensation(ComponentKind)` SHALL condense strong components exactly as `Condensation()` does, and weak components into
a graph without edges, in the order of `WeaklyConnectedComponents()`.

#### Scenario: Weak components
- **WHEN** a graph with the edges `a -> b` and `c -> d` is condensed by weak components
- **THEN** the result has the components `a, b` and `c, d` and no edges

### Requirement: Merging paths through hidden vertices
`MergePaths(keep)` SHALL return a directed graph of the kept vertices with one edge for every path between kept vertices
whose inner vertices are all hidden and pairwise different. Each edge SHALL carry the original edges in path order. A
direct edge between kept vertices SHALL appear as a path of one edge, and a path back to its start as a self-loop.

#### Scenario: Two ways through hidden vertices
- **WHEN** `a -> b -> d` and `a -> c -> d` are merged keeping `a` and `d`
- **THEN** the result has two edges from `a` to `d`, each with two original edges

#### Scenario: Cycle of hidden vertices
- **WHEN** hidden vertices form a cycle
- **THEN** the method ends, and no path passes a hidden vertex twice

### Requirement: Trail cover
`EulerianTrailCover()` SHALL return trails that together use every edge exactly once, following edge directions on a
directed graph, and SHALL use the fewest trails possible.

#### Scenario: Four odd vertices
- **WHEN** a connected undirected graph has four vertices of odd degree
- **THEN** the cover has two trails

#### Scenario: Eulerian circuit
- **WHEN** a graph has an Eulerian circuit
- **THEN** the cover is one trail that is a circuit

#### Scenario: No edges
- **WHEN** a graph has no edges
- **THEN** the cover has no trails
