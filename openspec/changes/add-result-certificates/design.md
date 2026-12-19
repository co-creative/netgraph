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
