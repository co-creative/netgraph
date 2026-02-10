# Shortest Path Behavior

This document describes shortest-path behavior in the current MVP implementation.

## Supported Algorithms

- Dijkstra
- A*
- Bellman-Ford
- DAG shortest paths (single-source)

## Preconditions

- Source vertex must exist; otherwise `ArgumentException` (`source`).
- A* goal vertex must exist; otherwise `ArgumentException` (`goal`).
- Edge weights must be finite and non-negative; otherwise `ArgumentOutOfRangeException` (`weightSelector`).
- A* heuristic values must be finite; otherwise `ArgumentOutOfRangeException` (`heuristicSelector`).
- DAG shortest paths require an acyclic directed graph; otherwise `InvalidOperationException`.
- DAG shortest paths accept finite weights (including negative values).

## Result Contract

- `ShortestPathResult<TVertex>` stores source-based distance results for reached vertices.
- `GetDistance(vertex)` returns `double.PositiveInfinity` when unreachable.
- `TryGetPath(target, out path)` returns `false` when unreachable.
- Bellman-Ford returns `HasNegativeCycle` and `NegativeCycleVertices` for reachable negative cycle detection.

## Deterministic Tie Behavior

- When equal-cost alternatives exist, the first discovered path is retained.
- Discovery order is determined by outgoing edge enumeration order.
- In `DirectedAdjacencyGraph`, this corresponds to edge insertion order.
