## Context

Prototypes, .NET 11, Ryzen 9 9900X3D, median ms, all with output identical to the current engine:

| Dijkstra | 4-ary heap | 4-ary, packed state | radix heap |
|---|---:|---:|---:|
| roadNet-PA, weights 1..9 | 173 | 165 | 82 |
| roadNet-PA, random real weights | 161 | – | 108 |
| web-Google, weights 1..9 | 194 | 195 | 113 |
| web-Google, random real weights | 205 | – | 145 |
| Kronecker, 2^20 vertices | 717 | – | 419 |
| Kronecker, 2^22 vertices | 3186 | – | 1791 |

| Breadth-first search | top-down | with bottom-up steps |
|---|---:|---:|
| web-Google | 20 | 30 |
| Kronecker, 2^20 vertices | 61 | 60 |
| Kronecker, 2^22 vertices | 327 | 298, after building the reverse adjacency in 799 |

| PageRank | current | all passes parallel | with SIMD gather |
|---|---:|---:|---:|
| roadNet-PA | 127 | 69 | 61 |
| web-Google | 157 | 117 | 123 |

## Decisions

- **Radix heap, not a faster comparison heap.** Dijkstra pops ever larger distances, so a queue may sort by the highest
  bit in which a distance differs from the last one popped. Entries only move to lower buckets, sequentially, without the
  unpredictable comparisons that a heap makes among many equal distances.
- **Ties stay first-in, first-out.** Equal keys are always in the same bucket, and a bucket is emptied in the order in
  which it was filled, so the settle order is unchanged and needs no sequence numbers.
- **Keys are the bits of the distance.** For non-negative `double` and `float` values the bit pattern orders like the
  number; integers are used as they are. Other cost types (`decimal`, `BigInteger`, custom ones) keep the 4-ary heap.
- **No bottom-up breadth-first search.** Its gain comes from stopping at the first visited neighbor. The library promises
  the visit order and the parent of a top-down search, so every in-edge of an unvisited vertex must be read, and the gain
  is gone except on a large graph of low diameter, where it is 10 % and needs the reverse adjacency first.
- **No gather instructions.** Most vertices have few in-edges, and loading scattered values with one instruction is not
  faster than loading them one by one on this processor. It would also change the last bits of the scores.
- **PageRank's convergence test adds the change per fixed range of vertices, then the ranges in order,** on one thread
  and on many. That sum can differ from the previous one in the last bits, so in theory a run could stop a round
  earlier or later than before; scores after the same number of rounds are equal.

## Risks

- Creating the buckets costs about 0.1 µs, more than a tiny search takes, so graphs under 64 vertices keep the 4-ary heap.
  A search on a larger graph that stops at a very near target still loses up to 0.35 µs.
- A radix heap needs non-negative weights; the search already rejects others before it pushes.
