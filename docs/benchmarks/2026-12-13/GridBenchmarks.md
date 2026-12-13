```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                                  | Side | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|---------------------------------------- |----- |----------:|----------:|----------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Dijkstra                      | 300  | 58.220 ms | 3.0686 ms | 1.6050 ms |  1.00 |    0.04 | 2777.7778 | 1333.3333 | 555.5556 |  35.69 MB |        1.00 |
| NetCodeGraph_Dijkstra                   | 300  | 10.070 ms | 1.3046 ms | 0.6823 ms |  0.17 |    0.01 |   31.2500 |   31.2500 |  31.2500 |   1.57 MB |        0.04 |
| QuikGraph_AStar                         | 300  | 71.941 ms | 2.6981 ms | 1.1980 ms |  1.24 |    0.04 | 3875.0000 | 2000.0000 | 625.0000 |  38.66 MB |        1.08 |
| NetCodeGraph_AStar                      | 300  |  9.618 ms | 0.2887 ms | 0.1282 ms |  0.17 |    0.00 |   31.2500 |   31.2500 |  31.2500 |   1.57 MB |        0.04 |
| NetCodeGraph_ShortestPath               | 300  |  8.928 ms | 0.4148 ms | 0.1842 ms |  0.15 |    0.00 |   31.2500 |   31.2500 |  31.2500 |   1.57 MB |        0.04 |
| NetCodeGraph_ImplicitDijkstraEnumerable | 300  | 16.617 ms | 1.2679 ms | 0.6631 ms |  0.29 |    0.01 | 1437.5000 |  625.0000 | 375.0000 |  15.77 MB |        0.44 |
| NetCodeGraph_ImplicitDijkstra           | 300  | 12.799 ms | 0.9388 ms | 0.4910 ms |  0.22 |    0.01 |  515.6250 |  406.2500 | 375.0000 |  10.28 MB |        0.29 |
| NetCodeGraph_ImplicitDijkstraDense      | 300  |  8.696 ms | 0.2042 ms | 0.1068 ms |  0.15 |    0.00 |   31.2500 |   31.2500 |  31.2500 |   1.56 MB |        0.04 |
