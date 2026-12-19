# bipartiteness Specification

## Purpose
TBD - created by archiving change add-result-certificates. Update Purpose after archive.
## Requirements
### Requirement: Bipartition test
`Bipartition()` on an undirected graph SHALL return a `BipartitionResult<TVertex>` in O(V + E). When the graph is
bipartite, `IsBipartite` SHALL be true, `Left` and `Right` SHALL partition the vertices so that every edge joins the
two sides, and `OddCycle` SHALL be empty. Otherwise `IsBipartite` SHALL be false, `OddCycle` SHALL hold the vertices
of one cycle of odd length in order, and `Left` and `Right` SHALL be empty. The result SHALL be deterministic: the
first vertex in the graph's vertex order goes to `Left`.

#### Scenario: Even cycle
- **WHEN** `Bipartition()` runs on the cycle a–b–c–d–a
- **THEN** `IsBipartite` is true, `Left` is `[a, c]` and `Right` is `[b, d]`

#### Scenario: Triangle
- **WHEN** `Bipartition()` runs on a graph containing the triangle a–b–c
- **THEN** `IsBipartite` is false and `OddCycle` is a rotation of `[a, b, c]` or its reverse

#### Scenario: Self-loop
- **WHEN** the graph has a self-loop on vertex a
- **THEN** `IsBipartite` is false and `OddCycle` is `[a]`

### Requirement: Bipartition certificate
`BipartitionResult.Verify(graph)` SHALL check that every edge joins `Left` and `Right` (claim `Optimal`) or that
`OddCycle` is a closed walk of odd length along existing edges (claim `Witnessed`).

#### Scenario: Verified odd cycle
- **WHEN** the triangle result is verified against its graph
- **THEN** `IsValid` is true and the claim is `Witnessed`

### Requirement: Bipartite command
`graph run bipartite --input <file>` SHALL print whether the graph is bipartite with the two sides, or the odd cycle.
With `--json` it SHALL return `isBipartite`, `left`, `right` and `oddCycle`, and it SHALL support `--verify`.

#### Scenario: CLI odd cycle
- **WHEN** `graph run bipartite --input triangle.dot --json` runs
- **THEN** `isBipartite` is false and `oddCycle` has three vertices

