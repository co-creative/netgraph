## 1. Commands (each test-first in `CliFlowAndTreeCommandTests`, text and JSON, plus error cases)

- [ ] 1.1 `run max-flow`: flow, cut, missing capacity, source equal to target
- [ ] 1.2 `run spanning-tree`: Kruskal and Prim give the same total weight; disconnected input
- [ ] 1.3 `run bipartite-matching`: `--left-key`, automatic sides, not-bipartite error with hint
- [ ] 1.4 `run all-pairs`: matrix, unreachable `null`, negative cycle, `--max-vertices` cap
- [ ] 1.5 `run assignment`: CSV reading (quotes, header, stdin), `--maximize`, bad cell, potentials
  (`CliAssignmentCommandTests`)

## 2. Contract

- [ ] 2.1 Payload records in `GraphCliJsonContext`, regenerated schemas, `--verify` wiring; `CliJsonSchemaTests` and
  `CliVerifyTests` cover the new commands

## 3. Docs and finish

- [ ] 3.1 `GRAPH_CLI.md` rows, `ALGORITHMS.md`, graph-theory chapters on flows, spanning trees and matchings with
  CLI walkthroughs and versioned DOT inputs, `ASSIGNMENT.md` CLI walkthrough with a versioned CSV, `PROBLEMS.md` rows, release notes; `docs/ROADMAP.md` drops the
  sentence on the new commands
- [ ] 3.2 `dotnet build` and `dotnet test` green
