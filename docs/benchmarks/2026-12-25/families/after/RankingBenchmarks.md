```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                | Vertices | Mean      | Error     | StdDev    | Gen0     | Gen1     | Gen2     | Allocated |
|---------------------- |--------- |----------:|----------:|----------:|---------:|---------:|---------:|----------:|
| PageRank_100000       | 2000     |  4.933 ms | 0.3277 ms | 0.1714 ms | 281.2500 | 281.2500 | 281.2500 |   8.89 MB |
| Centrality_Directed   | 2000     | 13.969 ms | 0.2464 ms | 0.1289 ms | 234.3750 | 218.7500 | 218.7500 |   6.87 MB |
| Centrality_Undirected | 2000     | 20.784 ms | 0.5820 ms | 0.3044 ms | 187.5000 | 187.5000 | 187.5000 |   6.86 MB |
