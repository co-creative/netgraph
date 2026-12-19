## MODIFIED Requirements

### Requirement: All-pairs command
`graph run all-pairs --input <file>` SHALL compute all-pairs shortest distances with `--algorithm floyd-warshall`
(default) or `johnson`, using `--weight-key` (default `weight`). The JSON payload SHALL hold `vertices` (in graph
order), `distances` (a row per vertex, with `null` for unreachable; empty when there is a negative cycle) and
`negativeCycle` (edge references, empty when there is none). Johnson's algorithm on a graph with a negative cycle SHALL
be an algorithm error whose hint names `--algorithm floyd-warshall`. An input with more vertices than `--max-vertices` (default 500) SHALL be a usage error whose hint names
`--max-vertices` and `shortest-path`.

With `--verify`, the certificate SHALL be `{edges, firstEdge, negativeCycle}`. `edges` SHALL list, as edge
references ordered by `index`, each edge that is the first edge of some reported shortest path, once. `firstEdge`
SHALL be a matrix with the rows and columns of `distances`: the cell of row `i` and column `j` SHALL be the position
in `edges` of the first edge of a shortest path from `vertices[i]` to `vertices[j]`, and SHALL be `null` exactly when
`i` equals `j` or `distances[i][j]` is `null`. The row vertex SHALL be the `source` of that edge for a directed input,
and one of its ends for an undirected input. When there is a negative cycle, `edges` and `firstEdge` SHALL be empty and
`negativeCycle` SHALL hold the edges of the cycle in order.

#### Scenario: Size cap
- **WHEN** the input has 2,000 vertices and `--max-vertices` is not given
- **THEN** the command fails with exit code 1 before computing anything

#### Scenario: First edges as a matrix
- **WHEN** `graph run all-pairs --input route-map.dot --json --verify` runs on a directed graph of six vertices in
  which every vertex reaches the later ones
- **THEN** `certificate.firstEdge` has six rows of six cells, 15 of them numbers, and each number is a position in
  `certificate.edges`, which lists every edge once

#### Scenario: Diagonal and unreachable pairs
- **WHEN** `distances[i][j]` is `null`, or `i` equals `j`
- **THEN** `certificate.firstEdge[i][j]` is `null`

#### Scenario: Undirected input
- **WHEN** the input is the undirected path `a -- b -- c`
- **THEN** the cell from `c` to `a` points at the edge `b -- c`, written once in `edges` with its file `source` `b`

#### Scenario: Checkable without the tool
- **WHEN** a checker reads `vertices`, `distances`, `edges`, `firstEdge` and the weights of the input file
- **THEN** following the first edges from each vertex reaches every other vertex it has a distance to, at that
  distance, and a cell changed to another edge in `edges` makes some walk end at a different distance

#### Scenario: Negative cycle
- **WHEN** the input has a negative cycle and `--algorithm floyd-warshall` runs with `--verify`
- **THEN** `certificate.edges` and `certificate.firstEdge` are empty and `certificate.negativeCycle` holds the cycle
