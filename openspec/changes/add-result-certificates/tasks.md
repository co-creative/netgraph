## 1. Foundation

- [x] 1.1 `VerificationResult`, `CertificateClaim`, `CertificateViolation`, tolerance helper; tests for exact and
  relative comparison on int, decimal and double (`CostToleranceTests`)

## 2. Witnesses

- [ ] 2.1 Tests: `BellmanFordResult.NegativeCycle` is an ordered negative cycle (`NegativeCycleWitnessTests`);
  extract the cycle from the parent pointers
- [ ] 2.2 Tests: `AllPairsShortestPathResult.NegativeCycle` for Floyd–Warshall and Johnson; implement
- [ ] 2.3 Tests: `TopologicalSortResult.Cycle` is a directed cycle, `CycleVertices` is unchanged
  (`TopologicalCycleWitnessTests`); implement in the Kahn path
- [ ] 2.4 Tests: `MatchingResult.VertexCover` is a König cover from Hopcroft–Karp and null elsewhere; implement

## 3. Checkers (each test-first, with a tampered-certificate test and randomized graphs)

- [ ] 3.1 Shortest paths: `ParentEdge` accessor, `ShortestPathResult.Verify` (full run, point-to-point frontier
  check, detached parent cycle), `BellmanFordResult.Verify` (`ShortestPathVerificationTests`)
- [ ] 3.2 Topological sort and components, weak and strong (`StructureVerificationTests`)
- [ ] 3.3 Max flow and min cut (`MaxFlowVerificationTests`)
- [ ] 3.4 Minimum spanning forest, cycle property in O(E log V) (`SpanningForestVerificationTests`)
- [ ] 3.5 Matching, coloring, isomorphism (`MatchingColoringIsomorphismVerificationTests`)
- [ ] 3.6 Randomized differential test: every checker accepts the results of every algorithm that produces that
  result type on 500 seeded random graphs (`CertificateDifferentialTests`)

## 4. Assignment

- [ ] 4.0 Tests: potentials exposed and normalised, square and rectangular matrices, negative costs, a changed matrix
  detected (`AssignmentVerificationTests`); expose `RowPotentials` and `ColumnPotentials`, implement `Verify`

## 4b. Bipartiteness

- [ ] 4.1 Tests: even cycle, triangle, self-loop, disconnected, deterministic sides (`BipartitionTests`);
  implement `Bipartition()` and `BipartitionResult` with `Verify`

## 5. CLI

- [ ] 5.1 Tests: `--verify` adds `certificate` and `verification` for each supported command, uses a single-source
  certificate for `astar` and `bidirectional`, and fails with a hint elsewhere (`CliVerifyTests`); implement
- [ ] 5.2 Tests: `run bipartite`, text and JSON, with `--verify`; implement; regenerate the JSON schemas

## 6. Docs, playground, finish

- [ ] 6.1 `docs/CHECKING_RESULTS.md` with runnable C# (verify Dijkstra, a negative cycle, an odd cycle) and CLI
  walkthroughs; `docs/site.json`; reference pages; `GRAPH_CLI.md`; `docs/PROBLEMS.md` bipartite row; `docs/ROADMAP.md` drops the certificate sentences;
  release notes
- [ ] 6.2 Playground: verified badge on answers with a checker, with tests in the playground logic classes
- [ ] 6.3 Benchmark: checker time against algorithm time on the benchmark graphs (recorded in `dev/`, not claimed)
- [ ] 6.4 `dotnet build` and `dotnet test` green
