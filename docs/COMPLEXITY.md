# Complexity Reference

This document captures expected time complexity for core in-memory graph structures in the current MVP implementation.

## DirectedAdjacencyGraph

| Operation | Complexity | Notes |
|---|---:|---|
| `AddVertex` | amortized O(1) | Dictionary insertion. |
| `ContainsVertex` | O(1) average | Dictionary lookup. |
| `AddEdge` | amortized O(1) | Two vertex insert attempts + append to adjacency list and edge list. |
| `OutEdges(v)` | O(1) to fetch + O(k) to enumerate | `k` is out-degree of `v`. |
| Enumerate `Vertices` | O(V) | Iterates dictionary keys. |
| Enumerate `Edges` | O(E) | Iterates edge list. |

## UndirectedGraph

| Operation | Complexity | Notes |
|---|---:|---|
| `AddVertex` | amortized O(1) | Dictionary insertion. |
| `ContainsVertex` | O(1) average | Dictionary lookup. |
| `AddEdge` | amortized O(1) | Two vertex insert attempts + append in adjacency lists and edge list. |
| `AdjacentEdges(v)` | O(1) to fetch + O(k) to enumerate | `k` is incident-edge count of `v`. |
| Enumerate `Vertices` | O(V) | Iterates dictionary keys. |
| Enumerate `Edges` | O(E) | Iterates edge list. |

## Notes

- Complexity assumes well-behaved hash distribution from the configured vertex comparer.
- Memory usage is O(V + E) for directed graphs and O(V + E) for undirected graphs, with undirected adjacency storing each non-self edge in two vertex buckets.
