```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                        | Vertices | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2      | Allocated | Alloc Ratio |
|------------------------------ |--------- |----------:|----------:|---------:|------:|--------:|----------:|----------:|----------:|----------:|------------:|
| QuikGraph_BuildAndDijkstra    | 100000   | 313.44 ms | 11.785 ms | 6.164 ms |  1.00 |    0.03 | 6500.0000 | 4000.0000 | 2000.0000 |  64.72 MB |        1.00 |
| NetCodeGraph_BuildAndDijkstra | 100000   |  48.92 ms |  1.705 ms | 0.892 ms |  0.16 |    0.00 |  545.4545 |  454.5455 |  454.5455 |  26.96 MB |        0.42 |
| QuikGraph_BuildAndBfs         | 100000   |  77.28 ms |  2.380 ms | 1.057 ms |  0.25 |    0.01 | 4000.0000 | 2571.4286 | 1285.7143 |  36.45 MB |        0.56 |
| NetCodeGraph_BuildAndBfs      | 100000   |  18.82 ms |  1.064 ms | 0.557 ms |  0.06 |    0.00 |  687.5000 |  593.7500 |  593.7500 |  24.12 MB |        0.37 |
