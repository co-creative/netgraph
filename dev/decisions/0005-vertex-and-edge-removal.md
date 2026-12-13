# ADR 0005: Vertex and edge removal

## Context

Graphs could only grow. Every library surveyed in [Graph Libraries in Other Languages](../../docs/LIBRARY_LANDSCAPE.md) supports removal, and QuikGraph's mutable graphs offer `RemoveVertex`, `RemoveEdge` and predicate-based variants. The id-indexed storage from [ADR 0003](0003-id-indexed-core-and-generic-costs.md) makes removal less obvious than in QuikGraph's list-based graphs: vertex and edge ids are dense array indexes, and a cached topology, together with any algorithm result built on it, shares the store's id map and arrays.

## Decision

`IMutableDirectedGraph` and `IMutableUndirectedGraph` gain `RemoveVertex` and `RemoveEdge`. The concrete graphs also get `RemoveVertexWhere` and `RemoveEdgeWhere`, named after `HashSet<T>.RemoveWhere`, which return the number removed. `RemoveEdge` removes the first edge in insertion order that equals the argument by the edge type's own equality. This matches .NET collection semantics and QuikGraph: with the library's `Edge<T>`, `("a", "b")` removes one `a → b` edge and, in an undirected graph, does not match a stored `("b", "a")`.

Removal marks entries dead and leaves them in place, so removing an edge costs a walk of its source's adjacency. Removing a vertex costs its degree in an undirected graph, and a scan of all edges in a directed graph. The incoming-edge index behind `InEdges` is rebuilt after every change, so using it here would cost as much as the scan. The first read that needs dense ids (listing vertices or edges, enumerating adjacency, or running an algorithm) compacts the store once, into new arrays and in insertion order. Because the arrays are new, lists and results obtained earlier keep their contents. The first removal after a topology was handed out copies the id map and the source array that the topology shares, so earlier results also keep answering correctly. Compaction takes a lock behind a volatile flag, so concurrent readers stay safe, as they were before.

Ids stay internal, so they do not need to be stable: compaction renumbers freely.

## Consequences

Removal is cheap for single edges and for batches; a batch pays for one compaction. A loop that alternates a removal with a read pays a compaction each time, which costs O(V + E); the predicate overloads avoid that. The order of the remaining vertices and edges is the insertion order, so results stay deterministic. A randomized property test compares random sequences of additions and removals, across all four vertex kinds and both graph kinds, with a list model and with a freshly built graph.
