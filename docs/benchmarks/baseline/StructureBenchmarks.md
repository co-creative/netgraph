```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                       | Vertices | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |--------- |---------:|---------:|---------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Scc                | 100000   | 52.26 ms | 5.905 ms | 3.088 ms |  1.00 |    0.08 | 2500.0000 | 1200.0000 | 300.0000 |  36.87 MB |        1.00 |
| QuikGraph_TopologicalSort    | 100000   | 14.96 ms | 0.688 ms | 0.305 ms |  0.29 |    0.02 | 1156.2500 |         - |        - |  10.31 MB |        0.28 |
| NetCodeGraph_TopologicalSort | 100000   | 26.85 ms | 2.156 ms | 1.128 ms |  0.52 |    0.03 |  937.5000 |  125.0000 | 125.0000 |  12.89 MB |        0.35 |
