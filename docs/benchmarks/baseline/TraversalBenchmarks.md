```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method           | Vertices | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0      | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------- |--------- |---------:|---------:|---------:|------:|--------:|----------:|---------:|---------:|----------:|------------:|
| QuikGraph_Bfs    | 100000   | 22.08 ms | 1.594 ms | 0.834 ms |  1.00 |    0.05 | 1000.0000 | 187.5000 | 187.5000 |  10.84 MB |        1.00 |
| NetCodeGraph_Bfs | 100000   | 20.04 ms | 1.373 ms | 0.610 ms |  0.91 |    0.04 | 1031.2500 | 250.0000 | 218.7500 |  10.69 MB |        0.99 |
| QuikGraph_Dfs    | 100000   | 23.41 ms | 2.397 ms | 1.064 ms |  1.06 |    0.06 | 1156.2500 | 812.5000 | 343.7500 |  14.34 MB |        1.32 |
| NetCodeGraph_Dfs | 100000   | 17.30 ms | 1.326 ms | 0.694 ms |  0.78 |    0.04 | 1765.6250 | 406.2500 | 296.8750 |     16 MB |        1.48 |
