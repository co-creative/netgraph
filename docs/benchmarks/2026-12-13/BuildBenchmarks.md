```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                         | Vertices | Mean        | Error     | StdDev    | Ratio | Gen0      | Gen1      | Gen2     | Allocated  | Alloc Ratio |
|------------------------------- |--------- |------------:|----------:|----------:|------:|----------:|----------:|---------:|-----------:|------------:|
| QuikGraph_Build                | 100000   | 33,088.8 μs | 372.91 μs | 132.98 μs | 1.000 | 2866.6667 | 2133.3333 | 933.3333 | 26858370 B |        1.00 |
| NetCodeGraph_Build             | 100000   | 12,456.8 μs | 554.48 μs | 246.19 μs | 0.376 | 1078.1250 | 1015.6250 | 984.3750 | 20394462 B |        0.76 |
| NetCodeGraph_BuildPresized     | 100000   | 11,167.5 μs | 123.89 μs |  64.79 μs | 0.338 |  656.2500 |  656.2500 | 656.2500 | 14582424 B |        0.54 |
| NetCodeGraph_ReserveOnly       | 100000   |  1,978.7 μs |  89.36 μs |  39.68 μs | 0.060 |  275.3906 |  275.3906 | 275.3906 | 14575576 B |        0.54 |
| NetCodeGraph_AddEdgeChecksOnly | 100000   |    105.6 μs |   4.89 μs |   2.56 μs | 0.003 |         - |         - |        - |          - |        0.00 |
