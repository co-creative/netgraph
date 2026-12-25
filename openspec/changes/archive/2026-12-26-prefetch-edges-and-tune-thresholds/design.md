## Findings

Ryzen 9 9900X3D, median ms, prototypes whose output equals the current engine's:

| Dijkstra | current | edges ahead | packed state | packed, edges and state ahead |
|---|---:|---:|---:|---:|
| roadNet-PA | 100 | 85 | 91 | 91 |
| web-Google | 121 | 112 | 111 | 110 |
| GAP-road | 3347 | 2998 | 3072 | 3092 |
| Urand-21 | 2440 | 1945 | 2157 | 2188 |
| Kron-21 | 2580 | 1745 | 2031 | 1470 |

The weight of an edge is read through the edge array, in insertion order, so on a large graph nearly every one is a
cache miss. In PageRank on Kron-21, building the incoming lists on one thread took 530 to 730 of 880 to 970 ms.

## Decisions

- **Load edges ahead, keep separate state arrays.** It is the smallest change and faster on every graph. Packing the state
  helps further on Kron-21 only, costs time on Urand-21, and needs 16 bytes per vertex for a while.
- **Twelve edges ahead, within one vertex.** The next vertex is not known before its queue entry is popped.
- **The instruction exists on x86 only here;** elsewhere the hint does nothing.
- **Incoming lists in at most 12 parts,** and at most one per edge a vertex has on average, so that the counts never take
  more memory than the lists. The parts write behind each other: the order, and so every bit of the scores, is unchanged.
- **Thresholds that hold on both machines.** At 64 vertices, parallel centrality took 0.60 of the sequential time on 8 cores
  and 1.20 on 12 (24 threads); Floyd-Warshall at 128 took 0.83 and 1.25. The next size up is clearly faster on both.

## Measured result

BenchmarkDotNet, 1.2.0 to this change: Dijkstra on Kron-21 1,815 to 1,549 ms, Urand-21 1,974 to 1,873 ms, the other
graphs 3 to 5 % less; PageRank on Kron-21 531 to 320 ms, on Urand-21 517 to 368 ms. NetworKit stays ahead on Kron-21 in
both tasks (1,168 and 278 ms), and by more when both run on the processor's half with the large cache.

A first final run was slowed by an unknown load on the machine (unchanged code up to 2.3 times as slow) and was
discarded; the .NET side ran again, and the Python rows stay those of 2026-12-22. Benchmark classes now run in a process
each, because the order of classes in one process changed Kruskal's time from 35 to 52 ms.
