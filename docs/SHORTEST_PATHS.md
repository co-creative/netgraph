# Shortest Path Behavior

This document describes shortest-path behavior in the current implementation.

## Supported Algorithms

The current surface supports Dijkstra, A-star (A*), Bellman-Ford, and directed acyclic graph (DAG) single-source shortest paths.

## Preconditions

The source vertex must exist (otherwise `ArgumentException` on `source`), and A* also requires the goal vertex to exist (otherwise `ArgumentException` on `goal`). Edge weights must be finite and non-negative for Dijkstra and A* (`ArgumentOutOfRangeException` on `weightSelector`), and A* heuristic values must be finite (`ArgumentOutOfRangeException` on `heuristicSelector`). DAG shortest paths require an acyclic directed graph (`InvalidOperationException`) and accept finite weights, including negative values.

## Result Contract

`ShortestPathResult<TVertex>` stores source-based distance results for reached vertices. `GetDistance(vertex)` returns `double.PositiveInfinity` for unreachable vertices, and `TryGetPath(target, out path)` returns `false` when unreachable. Bellman-Ford additionally exposes reachable negative-cycle detection through `HasNegativeCycle` and `NegativeCycleVertices`.

## Deterministic Tie Behavior

When equal-cost alternatives exist, the first discovered path is retained. Discovery order is based on outgoing-edge enumeration order, which maps to edge insertion order in `DirectedAdjacencyGraph`.

## See Also

- [Complexity Notes](COMPLEXITY.md)
- [Maximum Flow / Minimum Cut](MAX_FLOW_MIN_CUT.md)
- [Graph Theory: Shortest Paths](graph-theory/04-shortest-paths.md)
