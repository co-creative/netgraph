## 1. Certificate (test first)

- [x] 1.1 `CliVerifyTests`: the route map certificate has `edges` (6 file edges) and a 6×6 `firstEdge` matrix with
  15 numbers, `null` on the diagonal and for unreachable pairs; the undirected path points the cell from `c` to `a`
  at `b -- c`, listed once; the negative cycle leaves `edges` and `firstEdge` empty (red), then the
  `AllPairsCertificate` record and builder in `GraphCli.Flows.cs` (green); `FirstEdgePayload` removed
- [x] 1.2 `CliVerifyTests`: an independent checker in the test, from `vertices`, `distances`, `edges`, `firstEdge`
  and the input weights, accepts the tool's certificate for Floyd–Warshall and Johnson and rejects one with a cell
  changed to another edge
- [x] 1.3 Regenerate `docs/schemas/v1/run-all-pairs.json` (`UPDATE_CLI_JSON_SCHEMAS=1`, `CliJsonSchemaTests`) and
  the `all-pairs-verify` and `all-pairs-negative-cycle-verify` snapshots (`UPDATE_CLI_JSON_SNAPSHOTS=1`,
  `CliJsonSnapshotTests`); review that `firstEdge` cells are `["integer", "null"]` and that no other schema or
  snapshot changes
- [x] 1.4 Measure `--json --verify` at the 500-vertex cap (Release build) and record it in `design.md`

## 2. Docs and finish

- [x] 2.1 `docs/CHECKING_RESULTS.md` names `{edges, firstEdge, negativeCycle}` and drops the remark that the
  certificate is much larger than the answer; ROADMAP, site navigation, playground and release notes need no change
- [x] 2.2 `openspec validate --all`, `dotnet build --no-incremental` without warnings and `dotnet test` green
