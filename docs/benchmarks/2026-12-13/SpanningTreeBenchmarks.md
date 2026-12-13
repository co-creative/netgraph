```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method               | Vertices | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|--------------------- |--------- |----------:|---------:|---------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Kruskal    | 100000   | 114.87 ms | 8.052 ms | 4.211 ms |  1.00 |    0.05 |  800.0000 |  600.0000 | 400.0000 |  36.98 MB |        1.00 |
| NetCodeGraph_Kruskal | 100000   |  39.83 ms | 1.028 ms | 0.538 ms |  0.35 |    0.01 |         - |         - |        - |   7.25 MB |        0.20 |
| QuikGraph_Prim       | 100000   | 241.10 ms | 7.788 ms | 4.073 ms |  2.10 |    0.08 | 8000.0000 | 3666.6667 | 333.3333 |  70.76 MB |        1.91 |
| NetCodeGraph_Prim    | 100000   |  62.53 ms | 2.563 ms | 1.341 ms |  0.55 |    0.02 |  250.0000 |  250.0000 | 250.0000 |  20.06 MB |        0.54 |
