# Shortest Path Behavior

This document describes shortest-path behavior in the current MVP implementation.

## Supported Algorithms

- Dijkstra
- A*

## Preconditions

- Source vertex must exist; otherwise `ArgumentException` (`source`).
- A* goal vertex must exist; otherwise `ArgumentException` (`goal`).
- Edge weights must be finite and non-negative; otherwise `ArgumentOutOfRangeException`.

## Result Contract

- `ShortestPathResult<TVertex>` stores source-based distance results.
- `GetDistance(vertex)` returns `double.PositiveInfinity` when unreachable.
- `TryGetPath(target, out path)` returns `false` when unreachable.

## Deterministic Tie Behavior

- When equal-cost alternatives exist, the first discovered path is retained.
- Discovery order is determined by outgoing edge enumeration order.
- In `DirectedAdjacencyGraph`, this corresponds to edge insertion order.
