# ADR 0008: API conventions fixed for 1.0

## Context

Version 1.0.0 ends the rule that public API breaks are acceptable. Four open roadmap items each need a convention that later work cannot change without a break: reading DOT and GML in the library, cancellation, graph views, and where new algorithms put their results.

## Decision

**File formats live in the main package.** GraphML, DOT and GML are read and written by `Net.Code.Graph` itself, in `Net.Code.Graph.Serialization` and its `GraphMl`, `Dot` and `Gml` namespaces. `GraphReader.Read` detects the format and returns a `GraphDocument` with string vertices and `AttributedEdge` edges that carry every attribute of the file. The `graph` tool and the playground use the same reader. `DotSerializer` moves from `Net.Code.Graph.Graphviz` to `Net.Code.Graph.Serialization.Dot`, and the `Net.Code.Graph.Graphviz` package is no longer published: one package for one concern (reading and writing graphs) is easier to find than a reader in one package and a writer in another.

**Cancellation.** An algorithm whose cost grows faster than O((V + E) log V), or that iterates to convergence, takes `CancellationToken cancellationToken = default` as its last parameter and checks it between units of work (a source vertex, an iteration, a round). Linear-time algorithms do not take a token: they finish faster than a caller could cancel them. A cancelled call throws `OperationCanceledException` and leaves no partial result.

**Parallelism is internal and deterministic.** Algorithms that repeat independent work per source vertex or per vertex (all pairs, betweenness, closeness, PageRank) run that work in parallel above a size measured with BenchmarkDotNet. Floating-point sums are combined in a fixed order that does not depend on the number of threads, so the result is bit-for-bit the same as the sequential one. There is no option to turn it on or off.

**Views.** `Reversed()`, `AsUndirected()` and `Subgraph(...)` return read-only views that follow later changes to the graph. `AsUndirected()` and `Subgraph(...)` keep the original edge objects. `Reversed()` returns `ReversedEdge<TVertex, TEdge>` values, so that every edge's `Source` is the vertex it leaves, as the graph interfaces require, with the original edge in `Original`. `Reversed()` and `AsUndirected()` reuse the adjacency index of the graph; a subgraph builds its own index of what it keeps, in O(V + E), without copying the vertex and edge objects.

**Result types.** New algorithm families put their extension methods in the root `Net.Code.Graph` namespace and their result types in `Net.Code.Graph.Algorithms.<Family>`, as the existing ones do. Randomized algorithms take an `int? seed`; with a seed the result is the same on every run and every machine.

## Consequences

Code that used `Net.Code.Graph.Graphviz` changes its `using` to `Net.Code.Graph.Serialization.Dot` and drops the package reference. The token parameters and views are additions and break nothing. Benchmarks decide the parallel thresholds, and `docs/PERFORMANCE.md` reports them.
