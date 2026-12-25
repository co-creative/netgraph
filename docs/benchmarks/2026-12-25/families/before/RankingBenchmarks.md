```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                | Vertices | Mean      | Error    | StdDev   | Gen0      | Gen1      | Gen2     | Allocated |
|---------------------- |--------- |----------:|---------:|---------:|----------:|----------:|---------:|----------:|
| PageRank_100000       | 2000     |  39.81 ms | 3.048 ms | 1.594 ms | 1000.0000 |  923.0769 | 615.3846 |  35.63 MB |
| Centrality_Directed   | 2000     | 161.62 ms | 5.819 ms | 2.584 ms | 8500.0000 | 2250.0000 |        - | 415.51 MB |
| Centrality_Undirected | 2000     | 245.64 ms | 1.190 ms | 0.622 ms | 9500.0000 | 2000.0000 |        - | 460.36 MB |
