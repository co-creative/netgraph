# cli-algorithm-commands Specification

## Purpose
TBD - created by archiving change add-cli-algorithm-coverage. Update Purpose after archive.

## Requirements

### Requirement: Max-flow command
`graph run max-flow --input <file> --source <s> --target <t>` SHALL compute a maximum flow with the library's
Edmonds–Karp algorithm, reading capacities from the edge attribute named by `--capacity-key` (default `capacity`).
It SHALL print the flow value and the minimum cut. With `--json` the payload SHALL hold `maxFlow`, `edgeFlows`
(an edge reference and its flow; edges with zero flow left out) and `minCut` with `sourceSide`, `sinkSide` and
`edges` (edge references). An edge
without a finite, non-negative numeric capacity SHALL be an algorithm error (exit code 4) naming the edge, as a missing
weight is. Source equal to target SHALL be a usage error. An undirected input SHALL be an algorithm error, because a
flow network is directed.

#### Scenario: Flow with cut
- **WHEN** `graph run max-flow --input network.dot --source s --target t --json` runs on a network with maximum
  flow 5
- **THEN** `maxFlow` is 5 and the capacities of `minCut.edges` sum to 5

#### Scenario: Missing capacity
- **WHEN** an edge has no `capacity` attribute
- **THEN** the command fails with exit code 4 and the message names that edge and the attribute

### Requirement: Spanning-tree command
`graph run spanning-tree --input <file>` SHALL compute a minimum spanning forest of the undirected projection with
`--algorithm kruskal` (default) or `prim`, using `--weight-key` (default `weight`; every edge weighs 1 when no edge has
the attribute). The
JSON payload SHALL hold `edges` (edge references), `totalWeight`, `componentCount` and `isSpanningTree`.

#### Scenario: Disconnected input
- **WHEN** the input has two components
- **THEN** `componentCount` is 2 and `isSpanningTree` is false, with exit code 0

### Requirement: Bipartite-matching command
`graph run bipartite-matching --input <file>` SHALL compute a maximum matching with Hopcroft–Karp. With
`--left-key <attribute>`, vertices whose attribute is `true` (or `1`) SHALL form the left side, and any value other
than `true`, `1`, `false` or `0` SHALL be an algorithm error naming the vertex. Without it, the
sides SHALL come from the bipartition test, and a graph that is not bipartite SHALL be an algorithm error (exit code 4)
whose hint lists the odd cycle. The JSON payload SHALL hold `left`, `right`, `edges` (edge references), `size` and
`vertexCover`.

#### Scenario: Cover equals matching size
- **WHEN** the command runs on a bipartite graph with `--json`
- **THEN** `vertexCover` has `size` vertices

#### Scenario: Not bipartite
- **WHEN** the input contains a triangle and `--left-key` is not given
- **THEN** the command exits with 4 and the hint names the triangle's vertices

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

### Requirement: Assignment command
`graph run assignment --matrix <file.csv>` SHALL read a cost matrix from a CSV file (RFC 4180, comma-separated,
invariant culture) whose first row holds the column names and whose first column holds the row names, and SHALL
compute a minimum-cost assignment with the library's Hungarian algorithm. `--maximize` SHALL find a maximum-value
assignment by negating the matrix, and SHALL report the total in the original values. `--matrix -` SHALL read stdin.
The JSON payload SHALL hold `rows`, `columns`, `pairs` (row name, column name, cost), `totalCost`, `rowPotentials` and
`columnPotentials` (maps keyed by name), and the command SHALL support `--verify`. A non-numeric or missing cell SHALL
be a parse error (`graph-parse-error`, exit code 3) naming its row, its column and its line.

#### Scenario: Workers and jobs
- **WHEN** `graph run assignment --matrix jobs.csv --json --verify` runs on a 3×4 matrix
- **THEN** `pairs` has three entries with distinct columns, and `verification.claim` is `"optimal"`

#### Scenario: Bad cell
- **WHEN** the cell in row `ann`, column `paint` holds `n/a`
- **THEN** the command exits with 3 and the message names `ann` and `paint`

### Requirement: Contract for new commands
Each new command SHALL support `--json` with a committed schema and `--verify`. Its text output SHALL follow the
style of the existing `run` commands.

#### Scenario: Verified max flow
- **WHEN** `graph run max-flow ... --verify --json` runs
- **THEN** `verification.claim` is `"optimal"`

### Requirement: Exact search commands
`graph run minimum-coloring`, `graph run hamiltonian-cycle` and `graph run optimal-tour` SHALL run the exact searches on a
graph file, with `--time-limit <seconds>` (default 10) and `--max-steps <n>` (default none). Reaching a limit SHALL NOT
be an error: the output SHALL say whether the answer is proved, and the exit code is 0. A limit that is negative or not
a number SHALL be a usage error. Coloring and tours SHALL read a directed file as undirected; the Hamiltonian cycle SHALL
follow the directions of a directed file. `--verify` SHALL check a minimum coloring.

#### Scenario: Limit reached
- **WHEN** `graph run hamiltonian-cycle --max-steps 0 --json` runs on a graph
- **THEN** `status` is `undecided` and the exit code is 0

#### Scenario: Verified optimum
- **WHEN** `graph run minimum-coloring --verify --json` runs on a complete graph of four vertices
- **THEN** `colorCount` is 4, `optimal` is true and `verification.claim` is `optimal`

### Requirement: Exact search questions
The question catalogue SHALL hold `fewest-colors`, `hamiltonian-cycle` and `shortest-tour`, each answered by its command.

#### Scenario: Solve a question
- **WHEN** `graph solve fewest-colors --input exams.dot` runs
- **THEN** it runs `graph run minimum-coloring` and prints its result

### Requirement: Path, trail and random tree commands
`graph run merge-paths --keep-key <attribute>` SHALL merge the paths through vertices whose attribute is not `true` or
`1`. `graph run trail-cover` SHALL print the fewest trails that use every edge once. `graph run random-tree` SHALL print
a random spanning forest of the undirected projection, repeatable with `--seed` and weighted with `--weight-key`.

#### Scenario: Trails of a street map
- **WHEN** `graph run trail-cover --json` runs on a graph with four vertices of odd degree
- **THEN** `trails` has two entries that together use every edge once

### Requirement: Random walk rules
`graph run random-walk` SHALL accept `--vanishing-factor <f>` or `--round-robin`. Both together, or `--round-robin` with
`--seed` or `--weight-key`, SHALL be a usage error.

#### Scenario: Conflicting rules
- **WHEN** `graph run random-walk --round-robin --seed 1` runs
- **THEN** it reports a usage error
