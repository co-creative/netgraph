```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                                  | Side | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|---------------------------------------- |----- |----------:|----------:|----------:|------:|--------:|---------:|---------:|---------:|----------:|------------:|
| QuikGraph_Dijkstra                      | 300  | 46.217 ms | 1.6677 ms | 0.8723 ms |  1.00 |    0.03 | 875.0000 | 812.5000 | 625.0000 |  35.69 MB |        1.00 |
| NetCodeGraph_Dijkstra                   | 300  |  2.228 ms | 0.0448 ms | 0.0199 ms |  0.05 |    0.00 |  62.5000 |  58.5938 |  58.5938 |   1.74 MB |        0.05 |
| QuikGraph_AStar                         | 300  | 56.620 ms | 2.6627 ms | 1.3926 ms |  1.23 |    0.04 | 888.8889 | 777.7778 | 555.5556 |  38.65 MB |        1.08 |
| NetCodeGraph_AStar                      | 300  |  7.700 ms | 0.1023 ms | 0.0535 ms |  0.17 |    0.00 |  46.8750 |  46.8750 |  46.8750 |   1.57 MB |        0.04 |
| NetCodeGraph_ShortestPath               | 300  |  2.387 ms | 0.0606 ms | 0.0269 ms |  0.05 |    0.00 |  62.5000 |  58.5938 |  58.5938 |   1.74 MB |        0.05 |
| NetCodeGraph_ImplicitDijkstraEnumerable | 300  | 13.430 ms | 1.0740 ms | 0.5617 ms |  0.29 |    0.01 | 453.1250 | 359.3750 | 328.1250 |  15.77 MB |        0.44 |
| NetCodeGraph_ImplicitDijkstra           | 300  | 10.943 ms | 0.2168 ms | 0.1134 ms |  0.24 |    0.00 | 437.5000 | 421.8750 | 421.8750 |  10.28 MB |        0.29 |
| NetCodeGraph_ImplicitDijkstraDense      | 300  |  7.200 ms | 0.1470 ms | 0.0653 ms |  0.16 |    0.00 |  62.5000 |  62.5000 |  62.5000 |   1.56 MB |        0.04 |
