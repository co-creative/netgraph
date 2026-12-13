```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                | Vertices | Mean      | Error    | StdDev    | Gen0       | Gen1      | Gen2     | Allocated |
|---------------------- |--------- |----------:|---------:|----------:|-----------:|----------:|---------:|----------:|
| PageRank_100000       | 2000     |  95.76 ms | 17.75 ms |  9.286 ms |  3833.3333 | 1833.3333 | 666.6667 |  35.63 MB |
| Centrality_Directed   | 2000     | 362.46 ms | 16.66 ms |  7.399 ms | 69000.0000 | 1000.0000 |        - | 415.52 MB |
| Centrality_Undirected | 2000     | 511.50 ms | 34.03 ms | 17.801 ms | 76000.0000 | 1000.0000 |        - | 460.36 MB |
