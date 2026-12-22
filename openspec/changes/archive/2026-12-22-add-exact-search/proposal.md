## Why

Some questions have no known fast algorithm: does a graph have a Hamiltonian cycle, how few colors does it need, what
is the shortest tour. The library answers the last two with heuristics that say nothing about how far they are from the
best answer, and the first not at all. The roadmap held exact answers back until they had a contract that ordinary
algorithms don't need: a time limit, and the best answer so far when it runs out.

## What Changes

- **A contract for exact searches:** `ExactSearchOptions` with a `TimeLimit` and a `MaxSteps`. When a limit is reached
  the method returns the best answer it has, with a proved lower bound and `IsOptimal` false. A cancelled token still
  throws, as everywhere else in the library.
- **`MinimumColoring()`** on undirected graphs: the fewest colors, with a clique that shows why fewer are impossible
  when one of that size exists. `Verify` proves the answer optimal in that case.
- **`HamiltonianCycle()`** on directed and undirected graphs: a cycle, a proof that there is none, or "undecided" at a
  limit.
- **`OptimalTravelingSalesmanTour(weight)`** on connected undirected graphs: the shortest closed walk through every
  vertex, on the same shortest-path distances as the heuristic.
- **The tool:** `graph run minimum-coloring`, `hamiltonian-cycle` and `optimal-tour`, each with `--time-limit` (10
  seconds by default) and `--max-steps`, and the questions `fewest-colors`, `hamiltonian-cycle` and `shortest-tour` in
  the catalogue.

Everything is an addition to the public API, the JSON schemas and the command tree; nothing breaks.

## Capabilities

### New Capabilities
- `exact-search`: exact answers to hard problems, with limits, bounds and the best answer so far.

### Modified Capabilities
- `cli-algorithm-commands`: three new `run` commands.

## Impact

- Library: new types in `Net.Code.Graph.Algorithms.Exact`, extension methods in the root namespace.
- Tool: three commands, payloads, schemas and catalogue questions. `--verify` covers `minimum-coloring`.
- Docs: a new page, the graph theory chapter on hard problems, problems page, catalog, complexity, release notes, and
  the roadmap loses its "Algorithms" section. The playground is unchanged: it has no way to stop a long computation.

## Divergences from QuikGraph

- QuikGraph's `TSP` searches for a Hamiltonian cycle of least weight, so it fails on a graph that is not Hamiltonian,
  and it takes directed graphs. Ours allows a walk to pass a vertex twice, as our heuristic does, and takes undirected
  graphs only.
- `HamiltonianPathGraphBuilder` and `IsHamiltonianGraphAlgorithm` try permutations or apply Dirac's theorem, and return
  a boolean. Ours returns the cycle.

## Non-goals

Exact answers for bisection, vertex cover and directed tours; parallel search; any speed claim.
