```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                | Side | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|---------------------- |----- |---------:|---------:|---------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Dijkstra    | 300  | 60.01 ms | 2.266 ms | 1.185 ms |  1.00 |    0.03 | 2888.8889 | 1555.5556 | 666.6667 |  35.69 MB |        1.00 |
| NetCodeGraph_Dijkstra | 300  | 24.32 ms | 1.227 ms | 0.642 ms |  0.41 |    0.01 | 1687.5000 | 1062.5000 | 906.2500 |  22.58 MB |        0.63 |
| QuikGraph_AStar       | 300  | 70.58 ms | 3.168 ms | 1.657 ms |  1.18 |    0.03 | 3750.0000 | 1875.0000 | 500.0000 |  38.65 MB |        1.08 |
| NetCodeGraph_AStar    | 300  | 25.89 ms | 2.190 ms | 1.145 ms |  0.43 |    0.02 | 1687.5000 | 1093.7500 | 906.2500 |  22.61 MB |        0.63 |
