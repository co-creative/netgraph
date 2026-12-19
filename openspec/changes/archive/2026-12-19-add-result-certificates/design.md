## Context

Results are `public sealed` types with internal constructors. They keep a snapshot of the id-indexed topology plus
arrays (`ShortestPathResult` holds `_cost` and `_parentEdge`; `MaxFlowResult` already exposes the min cut). Costs are
generic: `TCost : struct, INumber<TCost>`. LEDA's "certifying algorithms" (Mehlhorn, Näher) is the model: every
answer comes with a witness, and a separate checker small enough to trust validates it.

## Goals / Non-Goals

**Goals:** a uniform `Verify` on the results where a short proof exists; witnesses that are real proofs; checkers
that are independent of the algorithm cores; honest claims (`Optimal`, `Feasible`, `Witnessed`).

**Non-Goals:** certificates for NP-hard optimality or for "no" answers without short proofs; changing the meaning of
1.0 members; making verification automatic.

## Decisions

### `Verify` takes the graph; results stay lean
Results don't keep a reference to the caller's graph, and they shouldn't: the point is to check the answer against
the graph the caller has now, which may be a different object or a modified copy. So the signature is
`result.Verify(graph, weight[, tolerance])`. It is an instance method, so IntelliSense shows it on the result.
Alternative: a static `Certificates.Verify(...)` class. Rejected because it is harder to discover.

### Checkers in their own folder, sharing nothing with the cores
`Algorithms/Verification/` works on the public graph interfaces and dictionaries, not on `Topology` or the id
arrays. That costs some speed (hash lookups instead of arrays), and that is acceptable for an opt-in check. It also
means a bug in the core can't hide in the checker. The shortest-path checker needs the parent edges, which are
private today. Rebuilding them with `TryGetPath` per vertex would be O(V²), so the result gets a public
`ParentEdge(vertex)` accessor that is O(1).

### Early-stopped searches
`ShortestPathResult` marks finalized vertices (`_final`). A point-to-point run stops once the target is final, so
the other vertices have only tentative distances. With non-negative weights, any path to a finalized vertex x that
leaves F crosses some edge u→v with u in F, and costs at least d(u) + w ≥ max over F of d ≥ d(x). The frontier check
therefore proves the finalized distances optimal without a full run. With negative weights an early stop proves
nothing, and Dijkstra already rejects them.

### Producing certificates for path-only algorithms
A* and bidirectional search return a `GraphPath`, not a result with distances. For `--verify` the CLI computes a
certificate with a single-source run and checks the reported path against it. The run that produces the certificate
may use the library's algorithms. Only the checker must be independent of them.

### Witness extraction only on failure
Bellman–Ford: after detecting a relaxable edge, walk the parent pointers |V| steps to land on the cycle, then collect it.
Floyd–Warshall: reconstruct the cycle from the next-hop matrix at a vertex with a negative diagonal. Johnson: its
Bellman–Ford phase supplies the cycle. Kahn: among the vertices left over, walk incoming edges inside the leftover set
until a vertex repeats. Each is O(V + E) and runs only when the failure case happens, so the normal path doesn't
change.

### MST cycle property in O(E log V)
Root each tree of the forest, build binary-lifting tables for ancestors and the maximum edge weight on the way, and
answer one path-maximum query per non-forest edge. Alternative: O(V·E) naive path walks, which is too slow on large
graphs. Allocation: O(V log V) for the tables, made only during verification.

### König cover from the Hopcroft–Karp final BFS
After the last phase, alternating reachability from the unmatched left vertices gives Z. The cover is (Left \ Z) ∪
(Right ∩ Z). That is one more BFS, O(V + E), and an allocation of V flags. Hopcroft–Karp always computes it. That's
cheaper than storing state for later, and the cost is small next to the matching itself.

### Tolerance via generic math
`TCost` is `INumber<TCost>`. Checkers test for `IFloatingPointIeee754<TCost>` at runtime (or use a static helper
specialised by type) and apply the relative ε only for floating types. Integer and decimal comparisons are exact.

### Claims
`Optimal`: the certificate proves the answer is best (or the order or partition is correct).
`Feasible`: the answer satisfies the constraints, with no claim about optimality.
`Witnessed`: a "no" or "impossible" answer comes with evidence.
`Unverifiable`: a "no" without a short proof (isomorphism). It is reported as not valid, with a `NoCertificate`
violation, so tools and people never read it as verified. Heuristic results get no `Verify` method, so nothing
can claim more than the algorithm proves.

### CLI
`--verify` calls `Verify` with the same graph and selector the command used. Because of the additive JSON contract,
`certificate` and `verification` are top-level fields, present only when `--verify` is given. `certificate` carries
the evidence with edge references, so the MCP `verify` tool and the viewer's overlays can use it without re-running
anything.

### No `Verify` on the facade (decided)
`graph.Algorithms()...` returns the same result types, so `Verify` is already one dot away. A second entry point would
only double the API to document.

### Assignment duals (decided: in this change)
The Hungarian implementation already keeps a potential per row and per column (Jonker–Volgenant). Exposing them costs
two arrays the algorithm already computed. They are the linear-programming dual, so `AssignmentResult` becomes the
only result with an exact optimality certificate for a weighted matching problem. For n ≤ m (every row assigned):
u_i + v_j ≤ c_ij everywhere, equality on assigned pairs, and v_j = 0 for unassigned columns. The case with more rows
is the same with rows and columns swapped. The potentials are normalised so this form holds for every result.

## Implementation decisions

Settled while implementing the library side; the specs are updated where they named a different shape.

- **Generic verification types.** `VerificationResult<TVertex, TEdge>` and `CertificateViolation<TVertex, TEdge>`
  carry typed vertices and edges, so a caller (or the CLI) can turn edges into edge references without casts. Their
  constructors are internal, like every other result. `CertificateViolationKind` is an enum, and `Verify` takes an
  optional `double tolerance` (default 1e-9, validated finite and non-negative). Assignment has no graph, so
  `AssignmentResult.Verify` returns `VerificationResult<int, AssignmentCell>`: violations name cells
  (`AssignmentCell(Row, Column)`) as edges, vertex lists are empty, and a whole-row or whole-column violation names
  the line in its message.
- **`TryGetParentEdge` instead of `ParentEdge`.** A `TEdge?` return cannot say "none" for struct edges, so the accessor
  follows the `Try*` pattern. It returns false for the source and unreached vertices, in O(1).
- **A\* early stops.** A\* with an informative heuristic settles vertices out of distance order, so a correct result
  can fail the frontier check (`s→g` 10, `s→a` 1 with `h(a)` large: the edge to `a` leaves F below `d(g)`). The check
  is not weakened; such a result reports a `Frontier` violation, and the docs say to verify a full Dijkstra run. With a
  zero heuristic (plain point-to-point Dijkstra) the check proves the settled distances. The CLI's certificate for
  `astar` and `bidirectional` already comes from a single-source run.
- **Negative-cycle extraction.** Bellman–Ford continues relaxation rounds on copies of its distances and parents until
  the parent graph has a cycle (every parent-graph cycle is negative; one appears within a round of detection), and
  Floyd–Warshall runs the same search from a virtual source. That is O(V · E), only on the failure path, and does not
  depend on the state of the next-hop matrix after an overflow. Johnson's algorithm still throws on a negative cycle
  (1.0 behaviour), so its `NegativeCycle` is always empty. A floating-point cycle whose total is within the tolerance
  of zero is not accepted as negative.
- **All-pairs check without a cycle.** For every source s: d(s, s) = 0, every edge u→v with d(s, u) defined has
  d(s, v) defined and at most d(s, u) + w, and every reported distance is the cost of the reported path along graph
  edges. O(V · E + V² · L), L the longest reported path.
- **Kahn cycle.** Every leftover vertex has an incoming edge from another leftover vertex; walking those backwards from
  the first leftover vertex repeats a vertex, in O(V + E).
- **Components.** A new `ComponentKind { Weak, Strong }` selects the check on directed graphs; undirected graphs have a
  `Verify(graph)` overload. "No edge joins two components" applies to weak components only; strong components are
  proved maximal by the acyclic condensation.
- **Max flow.** `MaxFlowResult` gains `Source` and `Sink`. Flows pair with graph edges by position (both follow
  insertion order), so equal parallel edges stay apart. Edges from the sink side back must carry no flow
  (`CutNotSaturated`).
- **Matching.** `MatchingResult<TVertex, TEdge>` has no type constraints, and adding them would break 1.0 callers, so
  `Verify` is an extension method in `MatchingExtensions`. `VertexCover` lists the cover in vertex insertion order.
- **Assignment sign condition.** With n ≤ m the dual of "each column at most once" needs v_j ≤ 0; without it the
  potentials prove nothing for rectangular matrices. The check therefore also requires the potentials of the larger
  side (columns for square matrices) to be at most zero, which the Hungarian core's potentials always are.
- **Bipartition.** Each component's first vertex in insertion order goes to `Left`; both sides list vertices in
  insertion order. The odd cycle joins the two BFS tree paths to the nearest common ancestor.

## Implementation decisions (CLI)

- **Where `--verify` is accepted.** Every `run` command has the option, so that a command without a checker can
  answer with `usage-error` (exit code 1) and a hint listing the commands that have one, instead of the parse error
  (exit code 129) of an unknown option. Help shows it only on the commands with a checker: `shortest-path` (all four
  algorithms), `topological-sort`, `components`, `maximal-matching`, `coloring`, `isomorphism` and `bipartite`. One
  list (`GraphCli.VerifiableCommands`) drives both the help and the refusal. The library checkers for max flow,
  minimum spanning forest, all-pairs and assignment have no `run` command to attach to, so they stay library-only.
- **Certificate next to the answer.** `certificate` holds the evidence the checker used, even where that repeats a
  payload field (`colors`, `mapping`, the sides of `bipartite`), so a consumer such as an MCP `verify` tool reads it
  with little else; `componentOf` indexes into the payload's `components` and is read with its `kind`. Shapes: shortest path `{algorithm, source, distances, parentEdges, negativeCycle}` (distances and parent
  edges of reached vertices only; with a negative cycle only `negativeCycle`); topological sort `{order, cycle}`;
  components `{componentOf}` (vertex to its position in `components`); matching `{matching, vertexCover}`
  (`vertexCover` null for the greedy matching the command runs); coloring `{colors}`; isomorphism `{mapping}`;
  bipartite `{left, right, oddCycle}`.
- **Edge references through projections.** Commands that run on the directed or undirected projection of the input
  map each copied edge back to the file edge it copies, so a reference always names the edge as written in the file
  (both directions of an undirected edge share its index). On an undirected input a parent edge's `target` can
  therefore be the parent, not the vertex it is keyed under.
- **Names.** `claim` and violation `kind` are the library enum names in kebab case (`optimal`, `parent-not-tight`),
  like the error codes, and the schemas list their values. The tool adds one kind of its own, `path-cost`: for
  `astar` and `bidirectional` the reported answer (reachability and cost, within the relative tolerance 1e-9) must
  agree with the certified distance of the single-source Dijkstra run.
- **Exit code.** An invalid certificate does not change the exit code (0): the command ran, and the verdict is in
  `verification` (and in the text summary line `verification: valid (optimal)` or
  `verification: invalid (<claim>), <n> violation(s): <first message>`). "Not isomorphic" is always invalid by design.
  When the certificate run itself fails, such as Dijkstra on a negative weight that `astar` or `bidirectional` never
  examined, `--verify` fails with `algorithm-error` (exit code 4) and the Bellman-Ford hint; the playground instead
  keeps the answer and shows "not verified" with the reason.

## Implementation decisions (docs, playground, benchmark)

- **Playground.** `AnalysisResult` gains an `AnalysisVerdict` (valid, claim, first violation) for the questions with a
  checker: shortest path, topological order, components, cycles (strong components), spanning tree, matching and
  coloring. The shortest-path question gets the same treatment as the CLI: a full single-source run is the
  certificate and the reported path must agree with it. The badge reads `verified: <claim>` (greedy matching and
  coloring show `feasible`) or `not verified`, and links to the "Checking results" page.
- **Course.** "Types of graphs" now checks bipartiteness with `Bipartition()` instead of `GreedyColoring()`, since
  only the odd cycle proves the "no"; its CLI walkthrough uses `graph run bipartite`.
- **Benchmark.** `VerificationBenchmarks` times each checker against its algorithm on the benchmark graphs; the
  numbers are in `dev/CERTIFICATE_BENCHMARKS.md` (checkers cost 0.7 to 5 times the algorithm, from hash lookups on
  the public interfaces). No claim is made in `docs/`.

## Risks / Trade-offs

- [New public accessor (`ParentEdge`) is a permanent commitment] → keep it minimal and documented, and review it in
  the API check.
- [Checkers slower than the algorithms] → acceptable for an opt-in feature. A benchmark records the ratio on the
  benchmark graphs (no speed claim made).
- [Floating tolerance hides a real bug] → checkers report the margin in the violation message, and tests run each
  checker on both integer and double costs.

## Migration Plan

Additive. Release notes and `docs/CHECKING_RESULTS.md` explain the claims and the new witness members, and why the
old members keep their meaning.

## Open Questions

(none)
