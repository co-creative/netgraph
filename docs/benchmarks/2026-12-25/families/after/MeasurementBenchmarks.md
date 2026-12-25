```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                     | Vertices | Mean       | Error    | StdDev   | Gen0     | Gen1     | Gen2     | Allocated  |
|--------------------------- |--------- |-----------:|---------:|---------:|---------:|---------:|---------:|-----------:|
| DistanceMetrics_Directed   | 1000     | 5,842.5 μs | 65.99 μs | 29.30 μs |  15.6250 |   7.8125 |        - |  709.01 KB |
| DistanceMetrics_Undirected | 1000     | 9,512.5 μs | 86.84 μs | 45.42 μs |  31.2500 |  15.6250 |        - | 1498.99 KB |
| InDegrees_100000           | 1000     |   666.3 μs | 41.82 μs | 21.87 μs | 117.1875 | 117.1875 | 117.1875 | 2513.65 KB |
