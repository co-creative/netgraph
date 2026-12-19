## Context

The commands wrap existing library calls: `EdmondsKarpMaxFlow`, `KruskalMinimumSpanningForest` and
`PrimMinimumSpanningForest`, `HopcroftKarpMaximumBipartiteMatching`, `FloydWarshall` and `Johnson`. The tool turns a
`GraphDocument` (string ids and attributes) into a typed graph and reads weights from attributes with the shared
`--weight-key` helpers that existing commands use.

## Goals / Non-Goals

**Goals:** expose the certificate-rich algorithms with the same option names and output style as the existing
commands.

**Non-Goals:** new algorithms; assignment from a matrix; streaming output.

## Decisions

### Option names follow the existing commands
`--source` and `--target` as in `shortest-path`, and `--weight-key` with default `weight`. `--capacity-key` defaults
to `capacity`, the attribute name the docs' flow chapter uses. Alternative: reuse `--weight-key` for capacities.
Rejected because a flow file often carries both cost and capacity.

### Bipartite sides
An explicit attribute (`--left-key`) wins, because the user knows the model (workers and jobs). Without it, the
bipartition test decides. Its odd cycle becomes the hint, so the user sees why the graph can't be matched as
bipartite.

### All-pairs output cap
The output is V² numbers. 500 vertices is 250,000 numbers, a few MB of JSON. That is still usable for a person or an
agent. Anything bigger should be a `shortest-path` query or a library call. The cap is checked before computing.

Complexity: max flow O(V·E²) (Edmonds–Karp), MST O(E log V), Hopcroft–Karp O(E√V), Floyd–Warshall O(V³), Johnson
O(V·E log V). Allocation is dominated by the library algorithms, and the payload adds O(output).

### Assignment from a CSV matrix
The assignment problem is a table, not a graph, and forcing it into DOT (a complete bipartite graph with costs) would
make the common case awkward. A labelled CSV keeps row and column names, so the output reads as "ann → paint". The
reader is a small RFC 4180 parser in the tool, with no dependency. `--maximize` negates the matrix, because
`Hungarian` accepts negative costs, and reports totals in the original values.

## Risks / Trade-offs

- [`--left-key` truthiness is ambiguous] → accept only `true`, `1`, `false`, `0` (case-insensitive). Any other
  value is an algorithm error (exit code 4) naming the vertex; a vertex without the attribute is on the right.

## Implementation decisions

- **Exit codes.** The proposal spoke of a "graph-data error" with exit code 3. The tool has no such code: 3 is
  `graph-parse-error`, and the exit-code table of `GRAPH_CLI.md` gives 4 to "an edge lacks a numeric weight". A missing,
  non-numeric, non-finite or negative capacity is therefore exit code 4, worded as the weight errors are ("missing
  required capacity key 'capacity'"); so is a bad `--left-key` value. A bad CSV cell is a parse error of the matrix
  file: exit code 3, `graph-parse-error`, with the line in `location`. The delta spec states the measured codes.
- **Max flow needs a directed graph.** Both copies of an undirected edge would share one edge reference, so
  `edgeFlows` could not tell the direction of the flow. An undirected input is an algorithm error whose message says
  to write each edge in both directions, as the library page already advises. `--source` equal to `--target` is
  checked by the tool (usage error, exit code 1) before the library's `ArgumentException` (which would be 4).
- **Max-flow payload.** `edgeFlows` lists `{edge, flow}` for edges with non-zero flow, in file order; `minCut` holds
  `sourceSide` (search order), `sinkSide` (file order) and `edges`. The certificate is `{flows, sourceSide}`, with the
  flow of every edge, zero included, because that is what the checker reads.
- **Spanning-tree weights.** "Every edge 1 when absent" applies to the whole graph: when no edge has the
  `--weight-key` attribute, every edge weighs 1; when some do, an edge without a number is an algorithm error, as in
  `shortest-path`. Negative weights are allowed. The certificate is `{forest}`, the edge references of the forest.
- **Bipartite matching.** The payload also carries `left` and `right` (file order) and `inputDirected`, so the sides
  that were used are visible. The odd cycle is written closed (`a -> b -> c -> a`) in the hint, which names
  `graph run bipartite`; an edge inside one side of `--left-key` is an algorithm error naming the edge. The
  certificate reuses `{matching, vertexCover}` of `maximal-matching`, with the König cover filled in.
- **All-pairs.** `distances` is empty when Floyd–Warshall finds a negative cycle, because the distances are then
  undefined; `negativeCycle` holds its edges. Johnson's algorithm throws on a negative cycle: algorithm error with a
  hint to rerun with `--algorithm floyd-warshall`. An undirected edge is read in both directions, so a negative
  undirected edge is a negative cycle. The cap is checked after reading the graph and before any computation;
  `--max-vertices` below 1 is a usage error. The certificate is `{firstEdges, negativeCycle}`: `firstEdges` lists
  `{from, to, edge}` for every pair of different vertices joined by a path (a matrix with `null` cells was tried, but
  the schema generator cannot mark a nullable reference inside a generic list, so the schema rejected it), or only the
  cycle. Measured at the cap, on a random directed graph of 500 vertices and about 2,000 weighted edges (Debug build,
  tool start-up included): `--json` takes 0.7 s and writes 2.8 MB; `--json --verify` takes 1.6 s and writes 46 MB,
  nearly all of it `firstEdges`. The "few MB" estimate holds for the answer; the certificate is an opt-in cost.
- **Assignment payload.** `rows` and `columns` (file order), `pairs` `{row, column, cost}` in row order, `totalCost`,
  and `rowPotentials` and `columnPotentials` as maps keyed by name; row and column names must be unique and
  non-empty. With `--maximize` the potentials are negated back, so they are prices whose sums are at least each
  value and equal on assigned pairs; zero is written as `0`, never `-0`. The certificate repeats the potentials.
  The checker runs on the matrix that was solved (negated for `--maximize`). It names cells, not edges; the tool
  writes a cell as an edge reference from the row name to the column name with the row-major cell position as
  `index`, so `ViolationPayload` keeps one shape.
- **CSV reader.** `CostMatrixReader` in the tool: RFC 4180 quoting (`""` escapes, commas and line breaks inside
  quotes), CRLF or LF, empty lines skipped, numbers in the invariant culture. The first cell of the header is
  ignored. Errors name the line, and the row and column of a bad or missing cell.
- **Snapshots and samples.** The versioned inputs are `docs/graph-theory/dot/flow-network.dot` (also a playground
  sample) and `docs/data/workers-jobs.csv`; the snapshot tests resolve `*.csv` in `docs/data`.

## Migration Plan

Additive.
