# ADR 0006: Graph types in the root namespace

## Context

[ADR 0003](0003-id-indexed-core-and-generic-costs.md) put every algorithm extension class in the root `Net.Code.Graph` namespace, so that `using Net.Code.Graph;` reaches every algorithm. The graph types themselves stayed in two sub-namespaces: the edge and graph interfaces in `Net.Code.Graph.Abstractions`, and `Edge<T>`, `DirectedAdjacencyGraph` and `UndirectedGraph` in `Net.Code.Graph.Structures`. In practice nearly every program needed a second `using`, most often `using Net.Code.Graph.Abstractions;` to declare its own edge type with `IEdge<T>`, and every snippet in the documentation started with two or three `using` lines. QuikGraph keeps its graph types in its root namespace for the same reason.

## Decision

The eight types move to `Net.Code.Graph`: `IEdge<TVertex>`, `IReadOnlyDirectedGraph`, `IReadOnlyUndirectedGraph`, `IMutableDirectedGraph`, `IMutableUndirectedGraph`, `Edge<TVertex>`, `DirectedAdjacencyGraph` and `UndirectedGraph`. Their members do not change. The source files stay in the `Abstractions` and `Structures` folders, which still describe the layering in [Architecture](../ARCHITECTURE.md).

Result types stay in their `Net.Code.Graph.Algorithms.*` namespaces. Callers rarely name them, because `var` takes the type from the algorithm call, and keeping them out of the root namespace keeps IntelliSense in it short. `Net.Code.Graph.Serialization.GraphMl` and the internal `Net.Code.Graph.Core` also stay where they are.

## Consequences

`using Net.Code.Graph;` is enough to build a graph, declare an edge type and run any algorithm. This breaks source compatibility with 0.1.0-alpha.1: code with `using Net.Code.Graph.Abstractions;` or `using Net.Code.Graph.Structures;` no longer compiles, and the fix is to delete those lines. Binary compatibility also breaks, because type names change, so assemblies compiled against 0.1.0-alpha.1 have to be rebuilt. Both are acceptable while the version starts with 0.

Code that sits in a namespace under `Net.Code.Graph` and also imports another graph library, such as QuikGraph, which has its own `Edge`, `IEdge` and `UndirectedGraph`, now resolves those short names to this library first, because C# looks in enclosing namespaces before `using` directives. The library's own benchmarks name QuikGraph types with the `QuikGraph.` prefix for this reason.
