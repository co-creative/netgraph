```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                         | Vertices | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated  | Alloc Ratio |
|------------------------------- |--------- |------------:|------------:|----------:|------:|--------:|----------:|----------:|---------:|-----------:|------------:|
| QuikGraph_Build                | 100000   | 32,453.8 μs | 1,060.27 μs | 554.54 μs | 1.000 |    0.02 | 2866.6667 | 2133.3333 | 933.3333 | 26856006 B |        1.00 |
| NetCodeGraph_Build             | 100000   | 11,477.1 μs |   206.51 μs |  73.64 μs | 0.354 |    0.01 | 1078.1250 | 1015.6250 | 984.3750 | 20390538 B |        0.76 |
| NetCodeGraph_BuildPresized     | 100000   | 13,703.7 μs |   765.44 μs | 400.34 μs | 0.422 |    0.01 |  656.2500 |  656.2500 | 656.2500 | 14578981 B |        0.54 |
| NetCodeGraph_ReserveOnly       | 100000   |  2,007.0 μs |   287.79 μs | 127.78 μs | 0.062 |    0.00 |  359.3750 |  359.3750 | 359.3750 | 14575340 B |        0.54 |
| NetCodeGraph_AddEdgeChecksOnly | 100000   |    129.0 μs |     6.11 μs |   3.20 μs | 0.004 |    0.00 |         - |         - |        - |          - |        0.00 |
