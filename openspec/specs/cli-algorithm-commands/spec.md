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

#### Scenario: Size cap
- **WHEN** the input has 2,000 vertices and `--max-vertices` is not given
- **THEN** the command fails with exit code 1 before computing anything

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

