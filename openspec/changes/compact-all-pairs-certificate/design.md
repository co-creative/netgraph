## Context

The certificate of `graph run all-pairs --verify` was `{firstEdges, negativeCycle}`, with `firstEdges` a list of
`{from, to, edge}` objects. The change that added it (`add-cli-algorithm-coverage`) chose a list because a matrix of
nullable edge references could not be described: the schema generator cannot mark a nullable reference type inside a
generic list, so the generated schema rejected the `null` cells. Measured at the cap (random directed graph, 500
vertices, 2,000 weighted edges), the list made `--verify` output about 15 times larger than the answer.

## Decision

The certificate is

```json
{ "edges": [EdgeReference, ...], "firstEdge": [[int|null, ...], ...], "negativeCycle": [EdgeReference, ...] }
```

- `edges` holds each edge that is the first edge of some shortest path, once, ordered by `index` (file order).
- `firstEdge[i][j]` is a position in `edges`: the first edge of a shortest path from `vertices[i]` to `vertices[j]`.
  It is `null` exactly when `i == j` or `distances[i][j]` is `null`. Rows and columns follow `vertices`, as in
  `distances`.
- For an undirected input an edge is read in both directions, so the row vertex is one end of its first edge, not
  necessarily its `source`; the cell points at the file edge, which `edges` lists once.
- With a negative cycle, `edges` and `firstEdge` are empty and `negativeCycle` holds the cycle, as before.

The cells are `int?`, a nullable value type, which the schema generator writes as `["integer", "null"]`, as it does
for the `double?` cells of `distances`; the obstacle of the earlier design does not apply. Indexing into a shared list
keeps each edge reference written once. Writing the file index straight into the matrix would drop `edges`, but a
checker would then need the edge list of the file to know an edge's ends; with `edges` the certificate names the ends
itself, and the list is at most E long.

**Checking.** A checker that does not trust the tool takes the weights from the file and confirms, for every cell,
that the cell is `null` exactly on the diagonal and for pairs without a path, that each listed edge is the file edge
at its `index`, and that following the first edges from the row vertex (leaving each vertex by the edge whose end it
is, its `source` for a directed input) reaches the column vertex within V - 1 hops at a total weight equal to
`distances[i][j]`; that shows every distance is achieved. With `distances[i][i]` zero and the relaxation check that
no edge `u -> v` gives `distances[i][u] + w < distances[i][v]`, it proves the distances optimal. `CliVerifyTests` carries such a checker and shows that it accepts the tool's
certificate and rejects one with a changed cell. The tool's own `verification` is unchanged: it comes from the
library's `AllPairsShortestPathResult.Verify`.

## Complexity and allocation

Building the certificate walks every pair once and takes the first edge of `TryGetPath`, as before: O(V² · L) time,
L the length of the longest reported path, and the path allocations of `TryGetPath`. The library has no public
first-edge accessor, and adding one is out of scope. The certificate itself holds V² nullable integers and at most E
edge references, instead of up to V² records with three strings each. This is not a hot path: it runs once per
command, only with `--verify`, and the cap bounds V. Cancellation, parallelism, views and seeds (decision 0008) do
not apply.

## Measured size

Release build, a seeded random directed graph of 500 vertices and 2,000 edges with integer weights 1–100 (239,125
pairs joined by a path, 1,962 distinct first edges):

| Output | Before | After |
|---|---|---|
| `--json` | 3.0 MB (3,005,267 bytes) | 3.0 MB, byte-identical |
| `--json --verify` | 45.7 MB (45,707,584 bytes) | 6.8 MB (6,810,934 bytes) |

The matrix costs about what `distances` costs, because the tool writes indented JSON with one number per line; the
certificate went from about 15 times the answer to a little more than its size. Run times are left out: they varied
too much between runs to record (`--json` alone took from about 1 s to 6 s); the builder does the same `TryGetPath`
walk as before.

## Schema version

The versioning policy of `cli-json-output` ties `schemaVersion` to incompatible payload changes, and removing
`firstEdges` is one. It does not apply here: `run all-pairs` and its schema are listed under Unreleased and were never
published, so no released payload changes. `schemaVersion` stays 1 and `docs/schemas/v1/run-all-pairs.json` is
regenerated in place.

## Risks

- [A consumer parsed `firstEdges`] → the command is unreleased; the only consumers are in this repository, and the
  schema and snapshots change with it.
