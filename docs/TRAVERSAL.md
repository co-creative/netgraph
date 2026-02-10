# Traversal Behavior

This document defines current traversal behavior for directed graphs.

## Supported Algorithms

- Breadth-first search (BFS)
- Depth-first search (DFS, pre-order)

## Preconditions

- The start vertex must already exist in the graph.
- If the start vertex does not exist, traversal throws `ArgumentException` with parameter name `startVertex`.

## Deterministic Order Contract

- Traversal order follows the graph's outgoing edge enumeration order.
- In `DirectedAdjacencyGraph`, this corresponds to edge insertion order.
- DFS preserves this ordering contract by reversing push order on the internal stack.

## Visited-Set Behavior

- Traversal visits each vertex at most once.
- Cycles are handled safely by visited-set checks.
- `TraversalOptions<TVertex>.VertexComparer` controls vertex equality semantics in the visited set.

## Scope

- Current traversal starts from a single start vertex and returns only reachable vertices.
- Disconnected components are not automatically traversed by these methods.
