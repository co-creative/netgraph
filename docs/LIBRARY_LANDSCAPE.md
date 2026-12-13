# Graph Libraries in Other Languages

This page compares the main designs used by graph libraries in other languages with the design of Net.Code.Graph, and lists what this library takes from them. It is the reasoning behind Phase 21 in the [post-MVP plan](POST_MVP_PLAN.md). The descriptions summarize the libraries' documented designs; the speed figures for Net.Code.Graph come from [Performance](PERFORMANCE.md) and are measured against QuikGraph only.

## Seven designs

Generic, concept-based libraries such as the Boost Graph Library (BGL) and LEMON in C++, petgraph in Rust, JGraphT in Java and QuikGraph in .NET let users bring their own vertex and edge types and write algorithms against interfaces or traits. They are flexible and type-safe, but the ceremony is high, and in managed languages the hash lookups behind generic vertices dominate the running time.

NetworkX in Python stores graphs as nested dictionaries and accepts any hashable value as a vertex, with attributes on everything. It has the largest algorithm catalogue and very low friction, including subgraph and reversed views that copy nothing, but it runs one to two orders of magnitude slower than compiled libraries.

Integer-core libraries such as igraph (C), graph-tool (C++), rustworkx (Rust), NetworKit (C++ with OpenMP) and the Stanford Network Analysis Platform (SNAP) number vertices densely, keep the structure in compact arrays and store attributes in side tables. They are fast and memory-lean and are often parallel. Their cost is that integer ids leak into the API, and removing a vertex renumbers the others unless the library keeps gaps, as the `StableGraph` types of petgraph and rustworkx do.

Linear-algebra libraries, GraphBLAS and LAGraph, express algorithms as sparse matrix operations over semirings: a breadth-first search (BFS) step is a masked sparse matrix-vector product. This is the fastest approach at scale and parallel by nature, and also the hardest to write and read.

Functional libraries such as Haskell's fgl (inductive graphs) and alga (algebraic graphs) build graphs by composition, which makes them correct by construction and composable but slower and unfamiliar to most developers. Implicit-search libraries such as Rust's `pathfinding` crate take a successor function instead of a stored graph, which suits grids, puzzles and graphs too large to store. Graph engines such as Neo4j Graph Data Science, cuGraph and Spark GraphX project data into a compact in-memory form and run a catalogue of procedures on it, at the price of heavy infrastructure.

Two smaller ideas are worth noting. Guava's `common.graph` package in Java separates `Graph`, `ValueGraph` and `Network` so that the edge model is visible in the type. In JavaScript, graphology with sigma.js draws with WebGL and runs the force-directed layout in a Web Worker, which keeps large graphs interactive.

## Where Net.Code.Graph stands

Net.Code.Graph combines a typed, generic public API, as in QuikGraph and JGraphT, with a dense integer core and a cached compressed sparse row topology, as in igraph and rustworkx. Costs are generic numbers, as in petgraph and the BGL, results are objects rather than visitor callbacks, and the `Search` module provides implicit search over neighbour functions. rustworkx is the closest relative. This combination is what produced the measured 4 to 13 times speed-ups over QuikGraph, which is generic all the way down.

The integer-core design has known weak spots, and those are the current gaps: vertices and edges cannot be removed, directed graphs do not expose incoming edges, there are no zero-copy views, and long-running algorithms are neither cancellable nor parallel. The algorithm catalogue also lacks community detection, k shortest paths and isomorphism, there are no graph generators, the DOT and GML readers live in the `graph` tool instead of the library, and the viewer reaches the limits of the 2D canvas at about 20,000 vertices.

## What to take and what to leave

Phase 21 takes stable ids on removal from petgraph and rustworkx, incoming edges from the BGL and NetworkX, masked views from NetworkX and the BGL, parallelism from NetworKit and rustworkx, generators and broad file-format support from NetworkX, and WebGL rendering with a worker-based layout from sigma.js and graphology (tracked with the viewer in Phase 20). Direction-optimizing BFS and a single-instruction, multiple-data (SIMD) sparse product for PageRank bring the main GraphBLAS gains without adopting its programming model.

Three things are deliberately left out. Untyped attribute dictionaries in the style of NetworkX would give up the typed edges and weight functions that make the API safe. Exposing integer ids publicly, as igraph does, would leak the storage layout into user code. Visitor callbacks in the style of the BGL are covered by result objects and the streaming traversal with far less ceremony.

Before any claim that this library is faster than those in other languages, Phase 21 adds a cross-library benchmark against rustworkx, igraph and NetworKit on SNAP and GAP Benchmark Suite graphs.
