```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                       | Vertices | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |--------- |----------:|----------:|----------:|------:|--------:|---------:|---------:|---------:|----------:|------------:|
| QuikGraph_Scc                | 100000   | 32.291 ms | 1.0166 ms | 0.5317 ms |  1.00 |    0.02 | 562.5000 | 468.7500 | 312.5000 |  36.87 MB |        1.00 |
| NetCodeGraph_Scc             | 100000   |  3.870 ms | 0.0654 ms | 0.0342 ms |  0.12 |    0.00 |  54.6875 |  54.6875 |  54.6875 |   3.15 MB |        0.09 |
| QuikGraph_TopologicalSort    | 100000   | 10.003 ms | 0.3204 ms | 0.1676 ms |  0.31 |    0.01 | 171.8750 |  31.2500 |  31.2500 |  10.31 MB |        0.28 |
| NetCodeGraph_TopologicalSort | 100000   |  1.419 ms | 0.0222 ms | 0.0116 ms |  0.04 |    0.00 |  21.4844 |  21.4844 |  21.4844 |   1.14 MB |        0.03 |
