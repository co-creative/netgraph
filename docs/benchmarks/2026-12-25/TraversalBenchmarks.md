```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method           | Vertices | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated   | Alloc Ratio |
|----------------- |--------- |------------:|------------:|----------:|------:|--------:|---------:|---------:|---------:|------------:|------------:|
| QuikGraph_Bfs    | 100000   | 11,581.2 μs |   701.28 μs | 366.78 μs |  1.00 |    0.04 | 328.1250 | 234.3750 | 234.3750 | 11097.22 KB |        1.00 |
| NetCodeGraph_Bfs | 100000   |    976.2 μs |    20.67 μs |  10.81 μs |  0.08 |    0.00 |  33.2031 |  33.2031 |  33.2031 |   879.36 KB |        0.08 |
| QuikGraph_Dfs    | 100000   | 12,878.1 μs | 1,006.85 μs | 526.60 μs |  1.11 |    0.05 | 453.1250 | 421.8750 | 359.3750 | 14681.79 KB |        1.32 |
| NetCodeGraph_Dfs | 100000   |  1,220.7 μs |    20.16 μs |   8.95 μs |  0.11 |    0.00 |  62.5000 |  62.5000 |  62.5000 |  1660.95 KB |        0.15 |
