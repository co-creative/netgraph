```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                        | Vertices | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2      | Allocated | Alloc Ratio |
|------------------------------ |--------- |----------:|----------:|---------:|------:|--------:|----------:|----------:|----------:|----------:|------------:|
| QuikGraph_BuildAndDijkstra    | 100000   | 224.43 ms | 18.284 ms | 8.118 ms |  1.00 |    0.05 | 5666.6667 | 3333.3333 | 1333.3333 |  64.71 MB |        1.00 |
| NetCodeGraph_BuildAndDijkstra | 100000   |  38.56 ms |  3.059 ms | 1.600 ms |  0.17 |    0.01 | 3769.2308 |  692.3077 |  615.3846 |  45.27 MB |        0.70 |
| QuikGraph_BuildAndBfs         | 100000   |  65.04 ms |  4.725 ms | 2.471 ms |  0.29 |    0.01 | 4000.0000 | 2625.0000 | 1250.0000 |  36.45 MB |        0.56 |
| NetCodeGraph_BuildAndBfs      | 100000   |  18.14 ms |  1.506 ms | 0.787 ms |  0.08 |    0.00 | 3765.6250 |  781.2500 |  609.3750 |  42.43 MB |        0.66 |
