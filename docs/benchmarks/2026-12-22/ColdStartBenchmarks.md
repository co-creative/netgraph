```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                        | Vertices | Mean      | Error    | StdDev   | Ratio | Gen0      | Gen1      | Gen2      | Allocated | Alloc Ratio |
|------------------------------ |--------- |----------:|---------:|---------:|------:|----------:|----------:|----------:|----------:|------------:|
| QuikGraph_BuildAndDijkstra    | 100000   | 120.12 ms | 2.832 ms | 1.257 ms |  1.00 | 2200.0000 | 2000.0000 | 1800.0000 |  64.72 MB |        1.00 |
| NetCodeGraph_BuildAndDijkstra | 100000   |  18.19 ms | 0.327 ms | 0.171 ms |  0.15 |  687.5000 |  656.2500 |  656.2500 |  31.27 MB |        0.48 |
| QuikGraph_BuildAndBfs         | 100000   |  37.19 ms | 2.562 ms | 1.340 ms |  0.31 | 1562.5000 | 1500.0000 | 1250.0000 |  36.45 MB |        0.56 |
| NetCodeGraph_BuildAndBfs      | 100000   |  10.14 ms | 0.247 ms | 0.129 ms |  0.08 |  578.1250 |  578.1250 |  578.1250 |  24.12 MB |        0.37 |
