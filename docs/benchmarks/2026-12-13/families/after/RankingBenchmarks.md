```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                | Vertices | Mean     | Error    | StdDev   | Gen0     | Gen1     | Gen2     | Allocated |
|---------------------- |--------- |---------:|---------:|---------:|---------:|---------:|---------:|----------:|
| PageRank_100000       | 2000     | 18.95 ms | 0.628 ms | 0.279 ms | 281.2500 | 281.2500 | 281.2500 |   7.58 MB |
| Centrality_Directed   | 2000     | 43.89 ms | 1.581 ms | 0.827 ms |  83.3333 |        - |        - |   2.47 MB |
| Centrality_Undirected | 2000     | 68.71 ms | 1.352 ms | 0.707 ms |        - |        - |        - |   2.47 MB |
