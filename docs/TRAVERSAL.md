# Traversal Behavior

This page defines traversal behavior for directed and undirected graphs.

## Supported Algorithms

The traversal surface currently supports breadth-first search (BFS) and depth-first search (DFS, pre-order).

## Preconditions

The start vertex must already exist in the graph. If it does not, traversal throws `ArgumentException` with parameter name `start`.

Both results are themselves the visit order: `graph.BreadthFirst(1)` can be enumerated, indexed and counted directly, and `VisitOrder` returns the same list.

## Deterministic Order Contract

Traversal order follows edge insertion order: outgoing edges in `DirectedAdjacencyGraph`, incident edges in `UndirectedGraph`. DFS is pre-order: it visits a vertex, then descends into its first unvisited neighbour before trying the next.

## Visited-Set Behavior

Traversal visits each vertex at most once, so cycles are safe. Vertex identity is the graph's own `VertexComparer`, chosen when the graph is created. Both traversals are iterative, so a path of a million vertices does not overflow the stack.

## Scope

Current traversal starts from one start vertex and returns only reachable vertices. Disconnected components are not traversed automatically by these methods.

## See Also

- [Shortest Paths](SHORTEST_PATHS.md)
- [Structure Analysis](STRUCTURE_ANALYSIS.md)
- [Graph Theory: Traversal and Reachability](graph-theory/03-traversal-and-reachability.md)
