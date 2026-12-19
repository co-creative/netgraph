## Why

When an agent computes a graph answer, a human can't check it by looking at it: nobody can see that a path is the
shortest or that a flow is maximum. They can check a certificate, a small piece of evidence that a simple, separate
checker validates in linear time. Distance potentials prove a shortest-path tree, an equal-capacity cut proves a
maximum flow, an odd cycle proves that a graph is not bipartite. With certificates, "the agent ran Dijkstra" becomes
"verified: true", which is cheap for both a person and a second agent to trust.

The library already holds most of the evidence (distances and parent edges, min cut, colorings), but it exposes no way
to check it. Two of its witnesses aren't usable as proofs: `BellmanFordResult.NegativeCycleVertices` lists the
endpoints of edges that could still be relaxed, and `TopologicalSortResult.CycleVertices` lists vertices left after
Kahn's algorithm. Neither is a cycle. There is also no bipartiteness test.

## What Changes

- **`Verify` on result types:** the shortest-path, Bellman-Ford, all-pairs, topological sort, connected components,
  maximum flow, minimum spanning forest, matching, coloring and isomorphism results get a `Verify` method. It takes the
  caller's graph (and weight or capacity selector) and returns a `VerificationResult`: `IsValid`, `Claim` (what was
  proved: `Optimal`, `Feasible`, `Witnessed`, or `Unverifiable` for a "no" without a short proof) and a list of `CertificateViolation`s.
- **Real witnesses, added next to the existing members:**
  - `BellmanFordResult.NegativeCycle` and `AllPairsShortestPathResult.NegativeCycle`: the edges of one negative cycle,
    in order.
  - `TopologicalSortResult.Cycle`: the vertices of one directed cycle, in order.
  - `MatchingResult.VertexCover`: a minimum vertex cover of equal size (König), set by Hopcroft–Karp.
  - `AssignmentResult.RowPotentials` and `ColumnPotentials`: the dual potentials the Hungarian algorithm already
    keeps, which prove the assignment optimal.

  The existing `NegativeCycleVertices` and `CycleVertices` keep their meaning, and their docs point to the new members.
- **Assignment:** `AssignmentResult.Verify(costs)` checks the duals, the only exact certificate for a weighted
  matching problem in the library.
- **Bipartiteness:** `Bipartition()` on undirected graphs returns a `BipartitionResult<TVertex>` with `IsBipartite`,
  `Left` and `Right`, or an `OddCycle` as the witness. It is verifiable like the other results.
- **CLI:** `--verify` on the `run` commands for these results adds a `certificate` object (the evidence, with edge
  references) and a `verification` object (`valid`, `claim`, `violations`) to the JSON payload and a one-line summary to text output. A new `run bipartite` command is added.
- **Scope of the claim:** heuristics and approximations (tours, bisection, greedy coloring, approximate vertex cover,
  communities, PageRank) get no certificate, or a feasibility check only. They never claim optimality.

**Public API:** additive (new members, types and methods; no change to existing ones). **CLI:** additive (`--verify`,
`run bipartite`, `verification` field). **Docs/site/playground:** a new "Checking results" page; the playground
shows "verified" next to answers where a certificate exists. **Non-breaking.**

**QuikGraph divergence:** QuikGraph has no certificates or bipartition result, so there is nothing to diverge from.

**Non-goals:** certificates for "no" answers that have no short proof (isomorphism "no", Eulerian "no" beyond
degree evidence, maximum clique); proof formats meant for external
proof checkers.

## Capabilities

### New Capabilities

- `result-certificates`: `Verify`, `VerificationResult`, the claims each result can prove, and the new witness members.
- `bipartiteness`: the bipartition test with its odd-cycle witness.

### Modified Capabilities

(none)

## Impact

- `src/Net.Code.Graph/Algorithms`:
  - new `Verification/` holds the checkers and `VerificationResult`;
  - result types get `Verify` and the witness members;
  - Bellman–Ford, Floyd–Warshall/Johnson and Kahn's algorithm extract one cycle when they detect one;
  - Hopcroft–Karp builds the König cover;
  - new `Bipartition` extension, in the root namespace, with its result in `Algorithms.Structure`.
- `src/Net.Code.Graph.Tool`: `--verify` option, `verification` field, `run bipartite`.
- Docs: `docs/CHECKING_RESULTS.md` (new; listed in `docs/site.json`), the algorithm reference pages, `GRAPH_CLI.md`,
  `docs/PROBLEMS.md` (bipartite row), release notes. Playground: verified badge.
- Performance: verification is opt-in and costs no time when not called. Witness extraction runs only when the
  failure case occurs.

## Order

Depends on `add-cli-json-contract` (the `verification` field joins the versioned payloads). `add-result-overlays` and
`add-problem-catalog` use the certificates.
