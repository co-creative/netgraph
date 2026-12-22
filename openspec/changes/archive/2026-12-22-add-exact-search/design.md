## Context

`dev/decisions/0008-conventions-for-1.0.md` fixes cancellation (a cancelled call throws and leaves no partial result),
determinism and where result types live. It has no rule for a call that should stop early and still answer.

## Goals / Non-Goals

**Goals:** one contract for every exact search; deterministic answers when no time limit cuts the search; no recursion.
**Non-Goals:** competing with dedicated solvers such as Concorde.

## Decisions

**A limit is not a cancellation.** A limit is part of the question ("the best you can do in five seconds"), so reaching
it returns a result. Cancellation means nobody wants the answer, so it throws. `MaxSteps` exists beside `TimeLimit`
because a step count gives the same answer on every machine; a time limit cannot. Without options a search runs until it
has proved its answer.

**The heuristic answer always comes first.** Coloring and tours compute a complete heuristic answer before the search
starts and ignore the limits while doing so. A limit of zero therefore still gives a valid answer and a bound.

**Coloring: DSATUR branch and bound.** A greedy clique gives the lower bound, DSATUR the upper bound. Vertices with
fewer neighbors than the lower bound are removed repeatedly, since they can always be colored last; each connected part
of what remains is searched apart. A search node costs O(V) to choose a vertex and O(degree) to color it, on arrays
allocated once per part: O(V · colors) memory.

**Hamiltonian cycle: path extension with pruning.** The path grows from the first vertex, to the neighbor with the
fewest free neighbors first. After each step, O(V + E) checks discard the path when a free vertex has too few usable
edges or cannot be reached. The status has three values, because "no cycle" and "not decided" must not be confused.

**Tour: branch and bound on Held-Karp 1-trees.** The bound is a minimum 1-tree with vertex prices adjusted by
subgradient steps, O(V²) each. Branching forces or forbids edges at a vertex with three or more tree edges, and
propagates degree limits. An answer counts as optimal when no remaining branch can improve it by more than a relative
10⁻⁹, the tolerance of the checkers.

**Names.** `Minimum` and `Optimal` in the method names state what a finished search proves; `IsOptimal` states whether
this one finished.

## Risks / Trade-offs

- Exponential worst case → limits, the documentation says so on the first screen, and the tool has a default limit.
- A subtle bug would claim a wrong optimum → differential tests against brute force on hundreds of small graphs, and
  invariants (bound ≤ answer) at every step limit.
