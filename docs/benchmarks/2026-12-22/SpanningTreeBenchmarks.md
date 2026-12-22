```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method               | Vertices | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|--------------------- |--------- |----------:|---------:|---------:|------:|--------:|---------:|---------:|---------:|----------:|------------:|
| QuikGraph_Kruskal    | 100000   | 102.92 ms | 4.509 ms | 2.358 ms |  1.00 |    0.03 | 400.0000 | 400.0000 | 400.0000 |  36.98 MB |        1.00 |
| NetCodeGraph_Kruskal | 100000   |  37.32 ms | 0.345 ms | 0.153 ms |  0.36 |    0.01 |        - |        - |        - |   7.25 MB |        0.20 |
| QuikGraph_Prim       | 100000   | 144.64 ms | 9.360 ms | 4.895 ms |  1.41 |    0.05 | 750.0000 | 500.0000 |        - |  70.76 MB |        1.91 |
| NetCodeGraph_Prim    | 100000   |  50.39 ms | 1.037 ms | 0.542 ms |  0.49 |    0.01 | 181.8182 | 181.8182 | 181.8182 |  20.06 MB |        0.54 |
