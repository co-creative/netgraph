```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                        | Vertices | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2      | Allocated | Alloc Ratio |
|------------------------------ |--------- |----------:|----------:|---------:|------:|--------:|----------:|----------:|----------:|----------:|------------:|
| QuikGraph_BuildAndDijkstra    | 100000   | 415.22 ms | 23.315 ms | 8.314 ms |  1.00 |    0.03 | 5000.0000 | 3000.0000 | 1000.0000 |  64.71 MB |        1.00 |
| NetCodeGraph_BuildAndDijkstra | 100000   |  69.64 ms |  3.975 ms | 1.765 ms |  0.17 |    0.01 |  500.0000 |  500.0000 |  500.0000 |  26.96 MB |        0.42 |
| QuikGraph_BuildAndBfs         | 100000   | 106.63 ms |  7.269 ms | 3.228 ms |  0.26 |    0.01 | 3800.0000 | 2400.0000 | 1200.0000 |  36.45 MB |        0.56 |
| NetCodeGraph_BuildAndBfs      | 100000   |  21.07 ms |  1.463 ms | 0.765 ms |  0.05 |    0.00 |  687.5000 |  593.7500 |  593.7500 |  24.12 MB |        0.37 |
