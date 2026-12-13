# Performance Brief: Lessons from the Advent of Code Graph Engine

Status: draft, not yet a plan. It feeds phase `P12` (performance) and the decisions that come before it.

## Goal

The goal is to publish `Net.Code.Graph` as a NuGet package that is the fastest general-purpose graph library for .NET and that keeps the API that already exists here: easy to discover, scenario-first and deterministic.

This brief records what was learned while rewriting the graph code in the Advent of Code repository (`D:\dev\jhgbrt\advent-of-code\src\AdventOfCode\Common\Graph`). That code is narrow, covering only traversal, shortest paths and global min cut, but it was tuned hard and measured. The lessons below say what made it fast, what it gave up for that speed, and how the same ideas fit a general library.

## What made the AoC engine fast

### Map vertices to dense int ids once

Every algorithm in the AoC engine works on `int` vertex ids `0..V-1`, not on `TVertex`. A builder hands out ids when vertices are inserted, using `CollectionsMarshal.GetValueRefOrAddDefault`, which needs one hash lookup per vertex. After that, an algorithm hashes `TVertex` only twice: once to translate the start vertex or target into an id, and once to translate ids back when the result is read.

This had the largest effect. All per-run state (distance, parent, settled, seen) becomes a plain array indexed by id instead of a `Dictionary<TVertex, ...>` or `HashSet<TVertex>`. The current library allocates such dictionaries and sets in every Dijkstra, A*, BFS and Bellman-Ford run, and that is exactly the cost the AoC rewrite removed.

### Store adjacency in compressed sparse row (CSR) form

Adjacency is stored in three flat arrays: `offsets[V+1]`, `targets[E]` and `values[E]`. A vertex's neighbours are `targets[offsets[v]..offsets[v+1]]`, which can be handed out as a `ReadOnlySpan<int>`, with the matching weights as a `ReadOnlySpan<TValue>`. There is no per-vertex `List<T>`, no `IEnumerable` enumerator and no interface dispatch per edge, and the arrays sit contiguously in memory.

The graph is immutable once built. Building it means buffering the edges in parallel arrays and then filling the CSR arrays in two passes: first counting the degree of each vertex, then placing the edges.

### Choose the queue from the weights

| Situation | Queue |
|---|---|
| Unit weights | BFS with a plain FIFO over an `int[]` |
| `int` weights, largest weight ≤ 1024, no heuristic | Dial's bucket queue: buckets cycling modulo `maxWeight + 1` |
| Otherwise | `PriorityQueue<int, TCost>` with lazy deletion: push again on improvement, skip stale entries |

The largest weight is computed lazily and cached on the graph. A Fibonacci heap was removed because it was slower than the binary heap in every measurement, which is the usual result in practice.

### Generic cost through `INumber<TCost>`

Cost is generic (`int`, `long`, `double`, ...) instead of fixed to `double`. Integer costs are cheaper to compare, allow the bucket queue, and avoid the floating-point equality problems puzzles run into. The JIT specializes the code for each cost type.

### Search without materializing a graph

Many real problems, such as grids, game states and puzzle states, describe the graph only as a function `node -> neighbours`. The AoC `Search.BreadthFirst`, `Search.Dijkstra` and `Search.AStar` take such a function directly, and they stop when the target is found or a target predicate holds. Two overloads exist:

- an `IEnumerable` overload that is easy to call;
- a span-writer overload, `delegate int SpanWriter<T, TItem>(T node, Span<TItem> destination)`, plus a `maxDegree` parameter. Neighbours are written into a stack buffer, so expanding a node allocates nothing.

Inside the engine, a struct "expander" (`IExpander` with `EnumerableExpander` and `SpanExpander`) is passed as a generic type argument, so the JIT emits one specialized loop per overload instead of calling through a delegate or interface for each neighbour. Node-to-id interning uses a single `Dictionary<TNode, int>` with an optional `capacity` hint, and all other state lives in growable arrays.

### Pack search states into small value types

In AoC 2026 day 10 part 2, A* searches over joint states: the positions of several robots at once. Each state is packed into one `UInt128`, at `ceil(log2(cells))` bits per robot, and wrapped in a `readonly record struct State(UInt128 Packed)`. The engine interns every state it reaches in a dictionary, so hashing and equality run at least once per state. Packing keeps both down to two 64-bit words, stores each state inline in 16 bytes with no array per state, and makes heap entries and parent links plain value copies. An array or list of positions would need a custom comparer and a loop over its elements, or it would compare by reference, which is wrong, and every state would be a separate heap object. The gain was not benchmarked against those alternatives.

The library should not ship such a `State` type, because the packing (bits per field, number of fields) depends on the problem. It should guarantee that the pattern stays fast and offer one step further:

1. **Never undermine struct keys.** The implicit-search engine must use `EqualityComparer<TNode>.Default`, or an `IEqualityComparer<TNode>` the caller supplies, so struct nodes are never boxed. It must store nodes inline in its arrays. The AoC engine already does this, and the port must keep it, with a test that counts allocations for a struct node type.
2. **Offer a dense-key mode.** When a state maps onto a small integer range, the dictionary can be skipped entirely. A caller supplies an index function and a size, for example `Search.AStar(start, moves, isTarget, heuristic, index: s => (int)s.Packed, size: 1 << totalBits)`. All per-node state (cost, parent, settled) then lives in arrays indexed by that key, with no hashing at all. This applies when the key fits in an array, roughly up to 2²⁷ entries, which covers many grids and small state spaces. Day 10's real input needs more bits and would keep the hashed path. The benchmarks should compare the dense and hashed modes on the same problem.
3. **Document the pattern.** The implicit-search docs get a short "pack your state" example showing a `readonly record struct` over a `UInt128` or `ulong`, with `Pack` and `Unpack` methods, and they explain when the dense-key mode applies.

### Stop early

Breadth-first search, Dijkstra and A* all accept a target vertex or a target predicate and return as soon as it is settled. The current library's Dijkstra always explores the whole reachable graph.

### Small things that added up

- A `bool[] seen` per traversal instead of a `HashSet`.
- Pre-sizing builders through `TryGetNonEnumeratedCount`.
- A builder that copies its vertex index only if it is modified after a graph was built from it (copy-on-write).
- Building path reconstruction on parent ids and translating to `TVertex` only at the end.
- `readonly record struct` edges and result entries.
- Stoer–Wagner min cut rewritten from a Fibonacci heap to arrays plus a lazy max-heap: 2.1 s down to about 0.33 s on the AoC 2023 day 25 input.

## Measured results (AoC repository, Release, best of 7)

| Workload (500×500 grid, unit weights) | Before | After |
|---|---|---|
| Build graph | 68 ms, 160 MB | 19 ms, 42 MB |
| Shortest path on the graph | 20 ms | 5.5–6 ms (bucket queue) |
| A* on the graph | 20 ms | 20 ms (binary heap) |
| Implicit Dijkstra, span overload + capacity | 43 ms, 52 MB | 25 ms, 9 MB |

The same changes made real puzzles 10 to 100 times faster: 2019 day 6 went from 970 ms to 10 ms, 2022 day 12 from 955 ms to 60 ms, and 2024 day 18 part 2 from 623 ms to 7 ms.

**These numbers do not support a "fastest ever" claim.** They come from one fixture, a unit-weight grid, which favours the bucket queue, and they compare the AoC code only against its own earlier version. The first thing a measurement showed was distortion from tiered JIT, which taking the best of several runs fixed; BenchmarkDotNet handles this properly.

## What the AoC engine gave up, and what this library must keep

The AoC engine is faster partly because it does less. These shortcuts are not acceptable here as they stand:

| AoC shortcut | Why it is not acceptable here | Direction |
|---|---|---|
| The builder drops duplicate edges | Flow, Euler paths and MST depend on parallel edges, and `AddEdge` keeps them today | The CSR snapshot keeps every edge and gives each one an edge id, so `TEdge` can be retrieved and weights selected per edge |
| Tie-breaking is unspecified | Deterministic tie-breaking is documented and covered by QuikGraph parity tests | Keep the insertion order in CSR, and break heap ties with a sequence number; check that the bucket queue keeps FIFO order within a bucket, or document where it doesn't (ADR) |
| `EqualityComparer<TVertex>.Default` only | Graphs accept an `IEqualityComparer<TVertex>` | The vertex-to-id map uses the graph's comparer |
| The weight is stored on the edge | Weights come from `Func<TEdge, double>`, and edges are user types | Evaluate the selector once per edge into a `TCost[]` when snapshotting, and then never call it in the hot loop |
| Immutable graphs only | Mutable graphs are the friendly entry point | See the architecture below |
| Little input validation | The library validates inputs and fails fast | Validate at the API boundary, never inside the loop |

## Proposed architecture

The friendly mutable graphs stay as the front end, and the algorithms run on a frozen, array-based snapshot:

1. **Mutable front end (as today).** `DirectedAdjacencyGraph` and `UndirectedGraph`, the collection-expression construction and the facade all stay. Nothing changes for "time to first graph".
2. **Frozen snapshot.** `graph.Freeze()` (name to be decided) builds an immutable CSR view: a vertex-to-id map with the graph's comparer, edge ids, `TEdge[]`, and optionally reverse adjacency for in-edges and undirected graphs. Algorithms take the snapshot internally, so the public API does not change.
3. **Snapshot caching.** The mutable graph keeps a version counter. Algorithms reuse a cached snapshot while the version is unchanged and rebuild it after a mutation. Users who run many queries can hold the snapshot themselves.
4. **Array-based algorithm cores.** Each algorithm becomes a core that works on ids, plus a thin layer that translates `TVertex` at the boundary.
5. **Result objects backed by arrays.** Results keep `TVertex`-facing members but store arrays inside. `Distances` as an `IReadOnlyDictionary` can be a lazy view over the arrays.
6. **Implicit search as a new first-class module.** It ports `Search.*` from AoC: neighbour functions, span-writer overloads and target predicates. It adds the dense-key mode and keeps struct nodes free of boxing, as described under "Pack search states into small value types". Nothing in the current library covers this, and it is the most common real-world shape.

## Benchmark plan (P12, comes first)

No optimization and no claim before a baseline exists.

- **Project:** `src/Net.Code.Graph.Benchmarks` with BenchmarkDotNet and `[MemoryDiagnoser]`.
- **Contenders:** the current `Net.Code.Graph`, QuikGraph 2.5.0, and the AoC engine (copied in as a reference implementation, not shipped).
- **Fixtures:**
  - grids with unit and small integer weights;
  - sparse random graphs (E ≈ 4V) at 10⁴, 10⁵ and 10⁶ vertices;
  - dense graphs;
  - graphs with a skewed, power-law degree distribution;
  - large `double` weights;
  - disconnected graphs;
  - vertex types `int`, `string`, a `record struct` and a class with a custom comparer.
- **Workloads:**
  - building a graph;
  - BFS and DFS;
  - single-source Dijkstra, and Dijkstra to one target;
  - A*;
  - Bellman-Ford;
  - SCC and topological sort;
  - MST;
  - max flow;
  - implicit search on a grid;
  - implicit search over packed joint states, in hashed and dense-key modes.
- **Guardrail:** save the results as baselines, and fail CI on a regression above an agreed threshold.

## Decisions needed before writing code

1. **API breaks.** The approved public API (`Contracts/PublicApi.approved.txt`) is version 0.1.0-alpha. Breaking it now is cheap; after a release it is not. Is breaking it acceptable?
2. **Cost type.** Should cost be generic (`INumber<TCost>`) or stay `double`? This changes every shortest-path signature, so it should be decided once.
3. **Target framework.** The AoC code is net11/C# 15 and this repository targets net10. Should the target move to net11, or should the ported code be restricted to net10?
4. **Package id.** nuget.org already lists `net.code.graph` version `0.0.1-preview.1`. Confirm that it belongs to the same account before planning a release under that id.

## Suggested order

1. Record the decisions above, with ADRs where behaviour diverges.
2. P12: create the benchmark project and baseline the current library and QuikGraph.
3. Write the frozen snapshot and the id-based cores for BFS, DFS, Dijkstra and A*, behind the existing API, with the parity tests green.
4. Add the implicit-search module.
5. Port the remaining algorithm families to the snapshot, in order of measured gain.
6. Publish the benchmark results in the docs, and only then make speed claims in the README and package description.
7. P15: release automation. Nothing is pushed to nuget.org without an explicit go-ahead.
