```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method           | Vertices | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0      | Gen1     | Gen2     | Allocated   | Alloc Ratio |
|----------------- |--------- |----------:|----------:|----------:|------:|--------:|----------:|---------:|---------:|------------:|------------:|
| QuikGraph_Bfs    | 100000   | 19.886 ms | 0.4154 ms | 0.2173 ms |  1.00 |    0.01 | 1000.0000 | 187.5000 | 187.5000 | 11097.71 KB |        1.00 |
| NetCodeGraph_Bfs | 100000   |  1.506 ms | 0.1770 ms | 0.0786 ms |  0.08 |    0.00 |   31.2500 |  31.2500 |  31.2500 |   879.39 KB |        0.08 |
| QuikGraph_Dfs    | 100000   | 22.786 ms | 1.2318 ms | 0.6443 ms |  1.15 |    0.03 | 1156.2500 | 781.2500 | 343.7500 | 14682.43 KB |        1.32 |
| NetCodeGraph_Dfs | 100000   |  2.115 ms | 0.2727 ms | 0.1426 ms |  0.11 |    0.01 |   46.8750 |  46.8750 |  46.8750 |  1660.67 KB |        0.15 |
