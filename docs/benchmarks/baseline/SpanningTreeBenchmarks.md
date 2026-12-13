```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method               | Vertices | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0       | Gen1      | Gen2      | Allocated | Alloc Ratio |
|--------------------- |--------- |----------:|----------:|----------:|------:|--------:|-----------:|----------:|----------:|----------:|------------:|
| QuikGraph_Kruskal    | 100000   | 138.92 ms | 17.458 ms |  9.131 ms |  1.00 |    0.09 |   800.0000 |  600.0000 |  400.0000 |  36.98 MB |        1.00 |
| NetCodeGraph_Kruskal | 100000   |  75.01 ms |  2.163 ms |  1.131 ms |  0.54 |    0.04 |   285.7143 |  285.7143 |  285.7143 |   40.2 MB |        1.09 |
| QuikGraph_Prim       | 100000   | 240.29 ms |  3.507 ms |  1.557 ms |  1.74 |    0.11 |  7666.6667 | 3666.6667 |         - |  70.76 MB |        1.91 |
| NetCodeGraph_Prim    | 100000   | 306.59 ms | 39.785 ms | 20.809 ms |  2.22 |    0.20 | 13500.0000 | 7000.0000 | 1000.0000 | 143.52 MB |        3.88 |
