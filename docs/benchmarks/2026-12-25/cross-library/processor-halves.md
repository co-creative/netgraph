# The Kronecker graph on each half of the processor

The AMD Ryzen 9 9900X3D has two groups of six cores, and only one of them has the large level 3 cache. These runs keep
the process on one group (processor affinity `FFF` and `FFF000`) or let Windows choose (`FFFFFF`). Milliseconds, four
runs after a warm-up, timed with `Stopwatch` and `time.perf_counter`; the first two settings were each run twice.

| Task | Library | Group with the large cache | Other group | Windows chooses |
|---|---|---:|---:|---:|
| Breadth-first search | NetworKit 11.3 | 378 to 391 | 431 to 476 | 444 to 470 |
| Breadth-first search | Net.Code.Graph | 122 to 131 | 150 to 157 | 153 to 157 |
| Dijkstra | NetworKit 11.3 | 769 to 829 | 1,169 to 1,836 | 1,173 to 1,213 |
| Dijkstra | Net.Code.Graph | 1,426 to 1,459 | 1,604 to 1,611 | 1,607 to 1,612 |
| Dijkstra | Net.Code.Graph 1.2.0 | 1,855 to 1,906 | 1,927 to 1,947 | 1,928 to 1,946 |
| Strongly connected components | NetworKit 11.3 | 541 to 550 | 641 to 676 | 650 to 673 |
| Strongly connected components | Net.Code.Graph | 370 to 412 | 510 to 532 | 508 to 512 |
