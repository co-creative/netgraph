## Why

`graph run all-pairs --verify` at the default cap of 500 vertices writes about 46 MB of JSON, against 3 MB without
`--verify`. Nearly all of it is the certificate: `firstEdges` holds one `{from, to, edge: {source, target, index}}`
object per pair of vertices joined by a path, about 239,000 objects on a random graph of 500 vertices and 2,000
edges. The MCP server hands these payloads to agents, which pay for every byte. The certificate only needs, per pair,
which edge a shortest path starts with; a number per pair does that.

## What Changes

- The `all-pairs` certificate becomes `{edges, firstEdge, negativeCycle}`. `edges` lists each edge that starts some
  shortest path once, as an edge reference, in file order. `firstEdge` is a matrix laid out like `distances` (row
  and column order of `vertices`): each cell is the position in `edges` of the first edge of a shortest path from the
  row vertex to the column vertex, or `null` on the diagonal and for pairs without a path. `negativeCycle` is
  unchanged. With a negative cycle, `edges` and `firstEdge` are empty.
- The certificate stays checkable without the tool: from `vertices`, `distances`, `edges`, `firstEdge` and the
  weights in the input file, a checker can follow the first edges to confirm that every distance is achieved, and
  check that no edge gives a shorter path.
- The JSON schema `run-all-pairs.json` is regenerated.

**Public API:** unchanged (the payload records are internal to the tool). **CLI:** the shape of the `all-pairs`
certificate in `--json --verify` output changes. `run all-pairs` is listed under Unreleased in the release notes and
has not been published since 1.0.0, so no published contract changes and no compatibility promise is broken; the
schema version stays 1. Text output, exit codes and the `verification` object are unchanged. **Docs:**
`CHECKING_RESULTS.md` names the new shape and drops the remark that the certificate is much larger than the answer.
**Site, ROADMAP, playground:** no change (the playground has no all-pairs certificate; the roadmap does not mention
it). **Non-breaking** for the library.

**QuikGraph divergence:** none (CLI only).

**Non-goals:** a public first-edge accessor on `AllPairsShortestPathResult`; a CLI command that re-checks a
certificate from JSON; changing the JSON indentation of the tool.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `cli-algorithm-commands`: the `All-pairs command` requirement describes the certificate.

## Impact

- `src/Net.Code.Graph.Tool`: `AllPairsCertificate` record and its builder in `GraphCli.Flows.cs`;
  `FirstEdgePayload` is removed.
- `docs/schemas/v1/run-all-pairs.json`, the two `all-pairs` JSON snapshots, `CliVerifyTests`.
- `docs/CHECKING_RESULTS.md`.
