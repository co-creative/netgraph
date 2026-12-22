## Decisions

- **GAP-road** comes from the SuiteSparse Matrix Collection, with its own distances as weights: 23,947,347 vertices and
  57,708,624 directed edges.
- **Kron-21 and Urand-21** have 2^21 vertices and 2^25 undirected edges, stored in both directions, with integer weights
  from 1 to 255, like GAP's graphs at 2^27 vertices. Kronecker uses the parameters 0.57, 0.19, 0.19, 0.05, and shuffles
  the vertex ids. They are not bit-for-bit what GAP's generator would give at that scale.
- **Vertex 0 is the source everywhere,** as before. In the synthetic graphs it trades places with an endpoint of the
  first edge, so that it is never isolated.
- **Binary files:** two 64-bit counts, then sources, targets (32-bit) and weights (64-bit floating point). The SNAP graphs
  keep their numbering and weights.
- **Fewer repeats on large graphs:** a task that takes long is measured at least three times, instead of seven.
- **igraph must forget its answer.** It remembers that a graph is strongly connected and then skips the search (USA roads:
  8.0 s the first time, 0.5 s after that). The script adds and deletes an edge before every timed run.
- **Results are published as measured,** also where NetworKit wins: Dijkstra and PageRank on Kron-21, PageRank on Urand-21.
