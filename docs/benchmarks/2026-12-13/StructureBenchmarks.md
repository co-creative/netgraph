```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                       | Vertices | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |--------- |----------:|----------:|----------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Scc                | 100000   | 46.346 ms | 1.1568 ms | 0.6050 ms |  1.00 |    0.02 | 2454.5455 | 1090.9091 | 272.7273 |  36.87 MB |        1.00 |
| NetCodeGraph_Scc             | 100000   |  4.752 ms | 0.2406 ms | 0.1259 ms |  0.10 |    0.00 |   46.8750 |   46.8750 |  46.8750 |   3.15 MB |        0.09 |
| QuikGraph_TopologicalSort    | 100000   | 15.404 ms | 0.3488 ms | 0.1549 ms |  0.33 |    0.01 | 1203.1250 |   31.2500 |  31.2500 |  10.31 MB |        0.28 |
| NetCodeGraph_TopologicalSort | 100000   |  2.062 ms | 0.0904 ms | 0.0401 ms |  0.04 |    0.00 |   15.6250 |   15.6250 |  15.6250 |   1.14 MB |        0.03 |
