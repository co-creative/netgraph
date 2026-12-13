```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                     | Vertices | Mean      | Error     | StdDev    | Gen0       | Gen1       | Gen2     | Allocated |
|--------------------------- |--------- |----------:|----------:|----------:|-----------:|-----------:|---------:|----------:|
| DistanceMetrics_Directed   | 1000     | 197.01 ms |  4.626 ms |  1.650 ms |  5333.3333 |   333.3333 |        - |  32.83 MB |
| DistanceMetrics_Undirected | 1000     | 488.89 ms | 26.457 ms | 13.837 ms | 52000.0000 | 17000.0000 |        - | 314.64 MB |
| InDegrees_100000           | 1000     |  12.95 ms |  0.918 ms |  0.480 ms |   421.8750 |   375.0000 | 375.0000 |   7.68 MB |
