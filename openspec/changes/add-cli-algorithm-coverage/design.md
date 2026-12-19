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
  value is a graph-data error naming the vertex.

## Migration Plan

Additive.
