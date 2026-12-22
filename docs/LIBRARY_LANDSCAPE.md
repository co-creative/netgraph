# Other graph libraries

Net.Code.Graph combines a typed, generic API with a dense integer core; its closest relative is rustworkx. This page compares that design with the designs of graph libraries in other languages, as their documentation describes them, and says what the library borrows. The only speed figures are those in [Performance](PERFORMANCE.md), measured against QuikGraph and against rustworkx, igraph and NetworKit.

## Seven designs

Generic, concept-based libraries such as the Boost Graph Library (BGL) and LEMON in C++, petgraph in Rust, JGraphT in Java and QuikGraph in .NET let users bring their own vertex and edge types and write algorithms against interfaces or traits. They are flexible and type-safe, but take more code to set up, and in managed languages the hash lookups behind generic vertices take much of the running time.

NetworkX in Python stores graphs as nested dictionaries and accepts any hashable value as a vertex, with attributes on everything. It has a very broad algorithm catalog and views of subgraphs and reversed graphs that copy nothing, but as a pure Python library it runs far slower than compiled ones.

Integer-core libraries such as igraph (C), graph-tool (C++), rustworkx (Rust), NetworKit (C++ with OpenMP) and the Stanford Network Analysis Platform (SNAP) number vertices densely, keep the structure in compact arrays and store attributes in side tables. They are fast and memory-lean and are often parallel. Their cost is that integer ids leak into the API, and removing a vertex renumbers the others unless the library keeps gaps, as the `StableGraph` types of petgraph and rustworkx do.

Linear-algebra libraries, GraphBLAS and LAGraph, express algorithms as sparse matrix operations over semirings: a breadth-first search (BFS) step is a masked sparse matrix-vector product. This is the fastest approach at scale and parallel by nature, and also the hardest to write and read.

Functional libraries such as Haskell's fgl (inductive graphs) and alga (algebraic graphs) build graphs by composition, which makes them correct by construction and composable but slower and unfamiliar to most developers. Implicit-search libraries such as Rust's `pathfinding` crate take a successor function instead of a stored graph, which suits grids, puzzles and graphs too large to store. Graph engines such as Neo4j Graph Data Science, cuGraph and Spark GraphX project data into a compact in-memory form and run a catalog of procedures on it, at the price of heavy infrastructure.

Two smaller ideas are worth noting. Guava's `common.graph` package in Java separates `Graph`, `ValueGraph` and `Network` so that the edge model is visible in the type. In JavaScript, graphology with sigma.js draws with WebGL and runs the force-directed layout in a Web Worker, which keeps large graphs interactive.

## Where Net.Code.Graph stands

Net.Code.Graph combines a typed, generic public API, as in QuikGraph and JGraphT, with a dense integer core and a cached compressed sparse row topology, as in igraph and rustworkx. Costs are generic numbers, as in petgraph and the BGL, results are objects rather than visitor callbacks, and the `Search` module provides implicit search over neighbor functions. rustworkx is the closest relative. On the benchmarks in [Performance](PERFORMANCE.md) it is 2.3 to 21 times as fast as QuikGraph.

Compared with the libraries above, it has fewer algorithms in some families; the [algorithm catalog](ALGORITHMS.md) lists what it has.

## What to take and what to leave

Net.Code.Graph takes stable vertex identity on removal from petgraph and rustworkx, access to incoming edges from the BGL and NetworkX, and seeded graph generators from NetworkX. Views follow the masked views of NetworkX and the BGL, deterministic parallelism follows NetworKit and rustworkx, and reading GraphML, DOT, GML, JSON Graph Format and edge lists follows NetworkX's broad file support. The graph view's WebGL rendering and worker-based layout follow sigma.js and graphology. The main GraphBLAS gains are not adopted. Direction-optimizing BFS saves time by stopping at the first visited neighbor it finds, but Net.Code.Graph promises the visit order and parents of an ordinary search, which means reading all of them. A single-instruction, multiple-data (SIMD) sparse product for PageRank would change the last bits of the scores.

Three things are deliberately left out. Untyped attribute dictionaries in the style of NetworkX would give up the typed edges and weight functions that make the API safe. Exposing integer ids publicly, as igraph does, would leak the storage layout into user code. Visitor callbacks in the style of the BGL are not offered: results are objects, and implicit search covers the cases where code must act during a search.

[Performance](PERFORMANCE.md#against-libraries-in-other-languages) compares Net.Code.Graph with rustworkx, igraph and NetworKit on five graphs with up to 24 million vertices or 67 million edges. It is the fastest of the four in breadth-first search and strongly connected components on all five, and in Dijkstra on four; NetworKit is faster in Dijkstra on a Kronecker graph, and in PageRank on the two graphs with the most edges per vertex. The page explains where the comparison is not exact.
