# algorithm-advice Specification

## Purpose
TBD - created by archiving change add-problem-catalog. Update Purpose after archive.
## Requirements
### Requirement: Graph facts
For a question, the advisor SHALL measure only the facts that question's rules use, from this set: `directed`,
`vertexCount`, `edgeCount`, `weighted` (the weight attribute is present and numeric on every edge), `hasNegativeWeights`,
`isAcyclic`, `isBipartite`, `hasHeuristic` (the heuristic attribute is present on every vertex) and `density`. Each
fact SHALL be computed in O(V + E). `directed`, `vertexCount` and `edgeCount` are read from the graph and always
reported; a fact that no rule asked for is left out of `facts`.

#### Scenario: Negative weight detected
- **WHEN** `solve shortest-path` runs on a graph where one edge has weight -2
- **THEN** `facts.hasNegativeWeights` is true

### Requirement: Deterministic selection with reasons
Selection SHALL be a fixed, documented rule table per question. The same facts SHALL always give the same choice. The
result SHALL name the chosen algorithm, the `reasons` (sentences; where the choice depends on the graph, the deciding
reason cites a measured fact, and otherwise the reasons state the rule), and every rejected candidate with the reason
it was rejected. The initial rules SHALL include:
- shortest path: Bellman–Ford when there are negative weights, A* when a heuristic attribute is present and the
  weights are non-negative, otherwise Dijkstra;
- matching: Hopcroft–Karp when the graph is bipartite; otherwise the greedy maximal matching, with a reason stating
  that the answer is maximal and not necessarily maximum;
- spanning tree: Kruskal when edges ≤ V·log₂V, otherwise Prim;
- all pairs: Floyd–Warshall when density ≥ 0.25, otherwise Johnson;
- order: topological sort, and when the graph has a cycle, a reason stating that no order exists and that the result
  carries a cycle.

#### Scenario: Negative weights choose Bellman–Ford
- **WHEN** `graph solve shortest-path --input refunds.dot --source A --target F --json` runs on a graph with a
  negative edge and no negative cycle
- **THEN** `choice.algorithm` is `"bellman-ford"`, a reason cites the negative weight, and `rejected` holds `dijkstra`
  with a reason that Dijkstra requires non-negative weights

#### Scenario: Matching on a non-bipartite graph
- **WHEN** `solve matching` runs on a graph containing a triangle
- **THEN** the choice is the greedy maximal matching and a reason states that it is not necessarily maximum

### Requirement: Solve command
`graph solve <question> --input <file>` SHALL accept the question's inputs as options with the same names as the
`run` command. It SHALL measure facts, choose, run, and verify the result when a checker exists (`--no-verify` skips
this). With `--json` it SHALL return `schemaVersion`, `command` `"solve"`, `question`, `facts`, `choice`
(`algorithm`, `reasons`, `runCommand`: the equivalent `graph run` command line), `rejected`, `result` (the `run`
payload without its `schemaVersion`, `command`, `certificate` and `verification`, which is exactly what `runCommand`
prints with `--json`), `verification` (the checker's verdict, or null) and `links` (`docs`, the site addresses of the
question's pages, and `playground`, set when the input's text is a sample of the documentation and the playground has
the question, otherwise null). A question that applies only to directed graphs SHALL be an algorithm error on an
undirected graph, and an error of the chosen run SHALL be reported as the error of `solve` with the run's exit code. `--explain-only` SHALL stop after the choice and leave `result` and `verification`
null. A question key that isn't in the catalogue SHALL be a usage error whose hint names `graph questions`.

#### Scenario: Equivalent run command
- **WHEN** `solve` chooses Dijkstra for source A and target F on `route-map.dot`
- **THEN** `choice.runCommand` is `graph run shortest-path --input route-map.dot --source A --target F --algorithm dijkstra`
  and running it gives the same `result`

#### Scenario: Explain only
- **WHEN** `graph solve order --input deps.dot --explain-only --json` runs
- **THEN** `choice` is set and `result` and `verification` are null

### Requirement: Reasons in the playground
When the playground answers a question that has a rule table, it SHALL show the chosen algorithm and its first reason
under the answer.

#### Scenario: Reason shown
- **WHEN** the playground answers "Shortest path" on a sample with a negative weight
- **THEN** the answer is followed by a line naming Bellman–Ford and the negative weight

