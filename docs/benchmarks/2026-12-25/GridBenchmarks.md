```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                                  | Side | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0      | Gen1     | Gen2     | Allocated | Alloc Ratio |
|---------------------------------------- |----- |----------:|----------:|----------:|------:|--------:|----------:|---------:|---------:|----------:|------------:|
| QuikGraph_Dijkstra                      | 300  | 40.288 ms | 1.8829 ms | 0.9848 ms |  1.00 |    0.03 | 1000.0000 | 909.0909 | 727.2727 |  35.69 MB |        1.00 |
| NetCodeGraph_Dijkstra                   | 300  |  1.778 ms | 0.0130 ms | 0.0058 ms |  0.04 |    0.00 |   76.1719 |  72.2656 |  72.2656 |   1.74 MB |        0.05 |
| QuikGraph_AStar                         | 300  | 55.666 ms | 1.7983 ms | 0.9405 ms |  1.38 |    0.04 |  900.0000 | 800.0000 | 500.0000 |  38.65 MB |        1.08 |
| NetCodeGraph_AStar                      | 300  |  7.904 ms | 0.1046 ms | 0.0464 ms |  0.20 |    0.00 |   39.0625 |  39.0625 |  39.0625 |   1.57 MB |        0.04 |
| NetCodeGraph_ShortestPath               | 300  |  2.252 ms | 0.0378 ms | 0.0168 ms |  0.06 |    0.00 |   62.5000 |  58.5938 |  58.5938 |   1.74 MB |        0.05 |
| NetCodeGraph_ImplicitDijkstraEnumerable | 300  | 12.512 ms | 0.5872 ms | 0.3071 ms |  0.31 |    0.01 |  453.1250 | 359.3750 | 328.1250 |  15.77 MB |        0.44 |
| NetCodeGraph_ImplicitDijkstra           | 300  | 10.660 ms | 0.1085 ms | 0.0567 ms |  0.26 |    0.01 |  343.7500 | 328.1250 | 328.1250 |  10.28 MB |        0.29 |
| NetCodeGraph_ImplicitDijkstraDense      | 300  |  7.100 ms | 0.0762 ms | 0.0398 ms |  0.18 |    0.00 |   54.6875 |  54.6875 |  54.6875 |   1.56 MB |        0.04 |
