# Traversal Behavior

This document defines current traversal behavior for directed graphs.

## Supported Algorithms

The traversal surface currently supports breadth-first search (BFS) and depth-first search (DFS, pre-order).

## Preconditions

The start vertex must already exist in the graph. If it does not, traversal throws `ArgumentException` with parameter name `startVertex`.

## Deterministic Order Contract

Traversal order follows the graph's outgoing-edge enumeration order. In `DirectedAdjacencyGraph`, that means insertion order. DFS preserves the same public ordering contract by reversing push order on its internal stack.

## Visited-Set Behavior

Traversal visits each vertex at most once, and cycles are handled safely through visited-set checks. `TraversalOptions<TVertex>.VertexComparer` controls vertex equality semantics for that visited state.

## Scope

Current traversal starts from one start vertex and returns only reachable vertices. Disconnected components are not traversed automatically by these methods.

## See Also

- [Shortest Paths](SHORTEST_PATHS.md)
- [Structure Analysis](STRUCTURE_ANALYSIS.md)
- [Graph Theory: Traversal and Reachability](graph-theory/03-traversal-and-reachability.md)
