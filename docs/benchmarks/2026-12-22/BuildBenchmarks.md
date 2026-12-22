```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                         | Vertices | Mean         | Error        | StdDev     | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated  | Alloc Ratio |
|------------------------------- |--------- |-------------:|-------------:|-----------:|------:|--------:|----------:|----------:|---------:|-----------:|------------:|
| QuikGraph_Build                | 100000   | 17,876.11 μs | 1,228.114 μs | 642.327 μs | 1.001 |    0.05 | 1187.5000 | 1156.2500 | 968.7500 | 26857802 B |        1.00 |
| NetCodeGraph_Build             | 100000   |  7,943.72 μs |   206.429 μs | 107.966 μs | 0.445 |    0.02 | 1000.0000 |  992.1875 | 992.1875 | 20390587 B |        0.76 |
| NetCodeGraph_BuildPresized     | 100000   |  7,838.23 μs |   113.040 μs |  59.122 μs | 0.439 |    0.02 |  664.0625 |  664.0625 | 664.0625 | 14580662 B |        0.54 |
| NetCodeGraph_ReserveOnly       | 100000   |    492.77 μs |    42.965 μs |  22.471 μs | 0.028 |    0.00 |  247.0703 |  247.0703 | 247.0703 | 14575202 B |        0.54 |
| NetCodeGraph_AddEdgeChecksOnly | 100000   |     73.84 μs |     0.486 μs |   0.216 μs | 0.004 |    0.00 |         - |         - |        - |          - |        0.00 |
