```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                        | Vertices | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2      | Allocated | Alloc Ratio |
|------------------------------ |--------- |----------:|---------:|---------:|------:|--------:|----------:|----------:|----------:|----------:|------------:|
| QuikGraph_BuildAndDijkstra    | 100000   | 126.55 ms | 7.457 ms | 3.311 ms |  1.00 |    0.03 | 2250.0000 | 2000.0000 | 1750.0000 |  64.71 MB |        1.00 |
| NetCodeGraph_BuildAndDijkstra | 100000   |  19.66 ms | 0.973 ms | 0.509 ms |  0.16 |    0.01 |  750.0000 |  718.7500 |  718.7500 |  31.26 MB |        0.48 |
| QuikGraph_BuildAndBfs         | 100000   |  33.76 ms | 2.226 ms | 1.164 ms |  0.27 |    0.01 | 1625.0000 | 1562.5000 | 1312.5000 |  36.45 MB |        0.56 |
| NetCodeGraph_BuildAndBfs      | 100000   |  10.23 ms | 0.068 ms | 0.024 ms |  0.08 |    0.00 |  578.1250 |  578.1250 |  578.1250 |  24.12 MB |        0.37 |
