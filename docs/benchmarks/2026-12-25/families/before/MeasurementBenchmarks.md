```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                     | Vertices | Mean       | Error     | StdDev    | Gen0      | Gen1      | Gen2     | Allocated |
|--------------------------- |--------- |-----------:|----------:|----------:|----------:|----------:|---------:|----------:|
| DistanceMetrics_Directed   | 1000     |  89.922 ms | 3.7191 ms | 1.9452 ms |  666.6667 |         - |        - |  32.83 MB |
| DistanceMetrics_Undirected | 1000     | 227.774 ms | 1.7329 ms | 0.7694 ms | 6333.3333 | 2666.6667 |        - | 314.64 MB |
| InDegrees_100000           | 1000     |   7.733 ms | 0.8514 ms | 0.4453 ms |  421.8750 |  421.8750 | 421.8750 |   7.68 MB |
