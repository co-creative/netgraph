```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                     | Vertices | Mean      | Error     | StdDev    | Gen0     | Gen1     | Gen2     | Allocated  |
|--------------------------- |--------- |----------:|----------:|----------:|---------:|---------:|---------:|-----------:|
| DistanceMetrics_Directed   | 1000     | 24.099 ms | 0.3083 ms | 0.1612 ms |  31.2500 |        - |        - |  320.39 KB |
| DistanceMetrics_Undirected | 1000     | 39.758 ms | 0.6970 ms | 0.3095 ms |  76.9231 |        - |        - |  695.75 KB |
| InDegrees_100000           | 1000     |  1.523 ms | 0.1694 ms | 0.0886 ms | 117.1875 | 117.1875 | 117.1875 | 2513.39 KB |
