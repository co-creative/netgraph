# result-certificates Specification

## Purpose
TBD - created by archiving change add-result-certificates. Update Purpose after archive.
## Requirements
### Requirement: Verification result
`Verify` SHALL return a `VerificationResult<TVertex, TEdge>` with `IsValid`, `Claim` (`Optimal`, `Feasible`, `Witnessed` or
`Unverifiable`) and
`Violations`, a read-only list of `CertificateViolation` (a kind, a message, and the vertices or edges involved).
`IsValid` SHALL be true exactly when `Violations` is empty. `Verify` SHALL NOT throw for an invalid certificate. It
SHALL throw `ArgumentNullException` for null arguments, and `ArgumentException` when the given graph doesn't contain
the result's vertices.

#### Scenario: Valid result
- **WHEN** `Verify` is called with the graph the result was computed on
- **THEN** `IsValid` is true and `Violations` is empty

#### Scenario: Graph changed after the computation
- **WHEN** an edge weight is lowered after Dijkstra ran, so that a shorter path exists, and `Verify` is called with
  the changed graph
- **THEN** `IsValid` is false and a violation names the edge whose constraint fails

### Requirement: Independent checkers
Checkers SHALL use only the result's public data and the graph passed to `Verify`. They SHALL NOT call the algorithm
that produced the result or share its core implementation. Each checker SHALL run in O(V + E) time unless its
requirement states otherwise.

#### Scenario: Tampered certificate detected
- **WHEN** a test builds a result whose distances are one too low on one vertex
- **THEN** the checker reports the violated edge constraint for that vertex

### Requirement: Shortest-path optimality
`ShortestPathResult` SHALL expose `TryGetParentEdge(vertex, out edge)` (the edge through which a finalized vertex was reached, or
none for the source and unreached vertices) in O(1). `ShortestPathResult.Verify(graph, weight)` SHALL check, over the
finalized vertices F:
- the source distance is zero;
- every finalized vertex other than the source has a parent edge from a finalized vertex, and following parent edges
  from any finalized vertex reaches the source (no detached parent cycles);
- every parent edge is tight, d(v) = d(u) + w;
- every edge between finalized vertices satisfies d(v) ≤ d(u) + w.

When F holds every vertex reachable from the source, it SHALL claim `Optimal`. When the search stopped early (a
point-to-point run), it SHALL additionally check that all weights are non-negative and that every edge from a
finalized vertex u to a non-finalized vertex has d(u) + w ≥ max over F of d. It SHALL then claim `Optimal` for the
finalized vertices. `BellmanFordResult.Verify` SHALL apply the full-run checks when there is no negative cycle.

#### Scenario: Dijkstra result proved optimal
- **WHEN** Dijkstra runs on a weighted graph and its result is verified
- **THEN** the claim is `Optimal`

#### Scenario: Detached zero-weight parent cycle
- **WHEN** a tampered result gives vertices x and y each other as parents over zero-weight edges, with distances that
  satisfy every edge constraint
- **THEN** `Verify` reports that x and y don't reach the source through their parent edges

### Requirement: Negative-cycle witness
When a negative cycle is reachable, `BellmanFordResult.NegativeCycle` SHALL hold the edges of one such cycle in order,
each edge's target being the next edge's source and the last edge's target the first edge's source. Otherwise it
SHALL be empty. `AllPairsShortestPathResult.NegativeCycle` SHALL behave the same (Johnson's algorithm throws on a negative cycle, so its results always have an empty witness). `Verify` SHALL check that the
edges form a cycle whose total weight is negative, and SHALL claim `Witnessed`. `NegativeCycleVertices` SHALL keep
its 1.0.0 meaning.

#### Scenario: Cycle with negative weight
- **WHEN** Bellman–Ford runs on a graph with the cycle B→C→D→B of total weight -1 reachable from the source
- **THEN** `NegativeCycle` lists those three edges in cycle order, and `Verify` is valid with claim `Witnessed`

### Requirement: Topological order or cycle
`TopologicalSortResult.Cycle` SHALL hold the vertices of one directed cycle in order when `HasCycle` is true, and
SHALL be empty otherwise. `Verify(graph)` SHALL check, for an acyclic result, that `Order` contains every vertex once
and that every edge goes forward in it (claim `Optimal`). For a cyclic result it SHALL check that consecutive
vertices of `Cycle`, and its last and first vertex, are joined by edges (claim `Witnessed`). `CycleVertices` SHALL
keep its 1.0.0 meaning.

#### Scenario: Cyclic dependency
- **WHEN** topological sort runs on a graph with edges a→b, b→c, c→a, c→d
- **THEN** `Cycle` is a rotation of `[a, b, c]` and `Verify` is valid

### Requirement: Maximum flow and minimum cut
`MaxFlowResult.Verify(graph, capacity)` SHALL check capacity bounds and flow conservation, that source and sink are on
different sides of the partition, that every cut edge is saturated, that `MaxFlow` equals the net flow out of the
source, and that it equals the cut capacity within the cost tolerance. On success it SHALL claim `Optimal`.

#### Scenario: Flow equals cut
- **WHEN** Edmonds–Karp runs on a network and its result is verified
- **THEN** the claim is `Optimal`

### Requirement: Minimum spanning forest
`MinimumSpanningForestResult.Verify(graph, weight)` SHALL check that the edges form a forest spanning every component
and that every non-forest edge weighs at least as much as each forest edge on the path between its endpoints (cycle
property). On success it SHALL claim `Optimal`. The check SHALL run in O(E log V).

#### Scenario: Swapped edge detected
- **WHEN** a forest edge is replaced by a heavier edge that still spans
- **THEN** the violation names the lighter non-forest edge and the forest edge it should replace

### Requirement: Matching, coloring, components, isomorphism
- `MatchingResult.Verify` SHALL check that no two matched edges share a vertex (claim `Feasible`). When `VertexCover`
  is set it SHALL also check that the cover touches every edge and has as many vertices as the matching has edges
  (claim `Optimal`). Hopcroft–Karp SHALL set `VertexCover`, and other matching algorithms SHALL leave it null.
- `GraphColoringResult.Verify` SHALL check that adjacent vertices have different colors (claim `Feasible`).
- `ConnectedComponentsResult.Verify(graph, kind)`, with `kind` weak or strong, SHALL check that the components partition the vertices, that each one is
  connected, and, for weak components, that no edge joins two of them (claim `Optimal`). For strong components it SHALL
  check mutual reachability within each component, and that the condensation is acyclic.
- `IsomorphismResult.Verify` SHALL check, when `IsIsomorphic` is true, that `Mapping` is a bijection that preserves
  edges in both directions (claim `Witnessed`). When `IsIsomorphic` is false it SHALL return claim `Unverifiable`, `IsValid` false and one violation of
  kind `NoCertificate` stating that no short certificate exists for "not isomorphic", so that an unproved answer
  never reads as verified.

#### Scenario: Greedy coloring is only feasible
- **WHEN** a greedy coloring is verified
- **THEN** the claim is `Feasible`, never `Optimal`

#### Scenario: König cover
- **WHEN** Hopcroft–Karp runs on a bipartite graph and its result is verified
- **THEN** `VertexCover` has as many vertices as the matching has edges, and the claim is `Optimal`

### Requirement: Assignment optimality
`AssignmentResult` SHALL expose `RowPotentials` and `ColumnPotentials`. `AssignmentResult.Verify(costs)` SHALL check,
for the side with fewer entries fully assigned, that the assignment is a valid one-to-one assignment, that
row potential + column potential ≤ cost for every cell, that equality holds on every assigned cell, and that every
unassigned column (or row, when there are more rows) has potential zero. It SHALL report a violated cell by row and
column. On success it SHALL claim `Optimal`. The check SHALL run in O(n · m).

#### Scenario: Square matrix proved optimal
- **WHEN** `Assignment.Hungarian` solves a 4×4 matrix with negative costs and its result is verified with the same
  matrix
- **THEN** the claim is `Optimal`

#### Scenario: Better assignment exists
- **WHEN** the matrix is changed after solving, so that a cheaper assignment exists, and the result is verified
- **THEN** a violation names a cell where the potentials exceed the cost

### Requirement: Cost tolerance
For integer and decimal costs, checkers SHALL compare exactly. For `float`, `double` and `Half` costs, checkers SHALL
treat a ≤ b as true when a - b ≤ ε · max(1, |a|, |b|), with ε = 1e-9 by default, and SHALL accept an optional
tolerance argument.

#### Scenario: Floating-point rounding
- **WHEN** a max flow over `double` capacities sums to 2.9999999999 against a cut capacity of 3.0
- **THEN** `Verify` is valid with the default tolerance

### Requirement: Verification in the CLI
`graph run <algorithm> --verify` SHALL, for algorithms with a checker, add to the JSON payload a `certificate` object
holding the data the checker used (for example distances and parent edges, the order or the cycle, flow per edge and
the cut, forest edges, matching and cover, colors, mapping, sides or odd cycle), with edges as edge references, and a
`verification` object with `valid`, `claim` (lower-case) and `violations` (`kind`, `message`, `vertices`, `edges`).
It SHALL print one summary line in text output. For `shortest-path` with `--algorithm astar` or `bidirectional`, which
return only a path, `--verify` SHALL produce the certificate with a single-source run from the source, and SHALL also
check that the reported path's cost equals the certified distance to the target. For an algorithm without a checker, `--verify` SHALL fail with `usage-error` and a hint
that lists the algorithms that have one. `claim` and `kind` SHALL be written in kebab case. An invalid certificate
SHALL NOT change the exit code.

#### Scenario: Verified shortest path
- **WHEN** `graph run shortest-path --input g.dot --source A --target F --verify --json` runs
- **THEN** the payload contains `verification.valid` true and `verification.claim` `"optimal"`

#### Scenario: Command without a checker
- **WHEN** `graph run pagerank --input g.dot --verify --json` runs
- **THEN** the payload holds `error.code` `"usage-error"`, exit code 1, and a hint that lists the commands with a
  checker

