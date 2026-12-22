## Context

All five work on the id-indexed `Topology`, are seeded where random, and return result objects.

## Decisions

- **`MergePaths` enumerates paths** by depth-first search from every kept vertex, without recursion, through hidden
  vertices that can still reach a kept one. The number of paths can grow exponentially, so it takes a cancellation token
  and the docs say so. Alternative: eliminate vertices as QuikGraph does; rejected because the result depends on the
  order around cycles.
- **A path back to its start is a self-loop**, as in QuikGraph.
- **`EulerianTrailCover` adds virtual edges** between vertices of odd degree (undirected) or from a vertex with too few
  outgoing edges to one with too many (directed), finds one circuit per component and cuts it at the virtual edges. With
  `k` virtual edges that gives `k` trails, and fewer than `k` cannot cover the component, so no trail is empty. Linear.
- **Separate method names for the walks**, not an extra parameter of `RandomWalk`: `(start, steps, weight, 42)` would
  become ambiguous between a seed and a factor.
- **Wilson's algorithm** gives exactly the uniform distribution (or the weighted one) in expected mean-hitting time; it
  can be slow on graphs with very uneven weights, so it takes a cancellation token. An edge of weight 0 is not in the
  graph; the forest has one tree per component of what is left.
- **The tool has no weak condensation**: `run components` already prints that answer.

## Risks

- Seeded results depend on `System.Random`'s seeded sequence, which .NET keeps stable; `RandomWalk` has the same risk.
