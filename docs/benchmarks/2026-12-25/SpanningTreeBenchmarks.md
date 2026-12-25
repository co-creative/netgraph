```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method               | Vertices | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|--------------------- |--------- |----------:|---------:|---------:|------:|--------:|---------:|---------:|---------:|----------:|------------:|
| QuikGraph_Kruskal    | 100000   | 100.53 ms | 1.569 ms | 0.821 ms |  1.00 |    0.01 | 333.3333 | 333.3333 | 333.3333 |  36.98 MB |        1.00 |
| NetCodeGraph_Kruskal | 100000   |  32.65 ms | 0.092 ms | 0.048 ms |  0.32 |    0.00 |        - |        - |        - |   7.25 MB |        0.20 |
| QuikGraph_Prim       | 100000   | 147.77 ms | 2.009 ms | 1.051 ms |  1.47 |    0.02 | 750.0000 | 500.0000 |        - |  70.76 MB |        1.91 |
| NetCodeGraph_Prim    | 100000   |  50.37 ms | 0.793 ms | 0.415 ms |  0.50 |    0.01 | 272.7273 | 272.7273 | 272.7273 |  20.06 MB |        0.54 |
