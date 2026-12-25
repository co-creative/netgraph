```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                         | Vertices | Mean         | Error      | StdDev     | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated  | Alloc Ratio |
|------------------------------- |--------- |-------------:|-----------:|-----------:|------:|--------:|----------:|----------:|---------:|-----------:|------------:|
| QuikGraph_Build                | 100000   | 17,677.18 μs | 834.253 μs | 436.331 μs | 1.001 |    0.03 | 1187.5000 | 1156.2500 | 968.7500 | 26855337 B |        1.00 |
| NetCodeGraph_Build             | 100000   |  7,898.32 μs | 271.929 μs | 142.224 μs | 0.447 |    0.01 | 1000.0000 |  992.1875 | 992.1875 | 20391100 B |        0.76 |
| NetCodeGraph_BuildPresized     | 100000   |  7,643.34 μs |  75.262 μs |  39.364 μs | 0.433 |    0.01 |  664.0625 |  664.0625 | 664.0625 | 14579535 B |        0.54 |
| NetCodeGraph_ReserveOnly       | 100000   |    508.81 μs |  38.671 μs |  17.170 μs | 0.029 |    0.00 |  311.5234 |  311.5234 | 311.5234 | 14574930 B |        0.54 |
| NetCodeGraph_AddEdgeChecksOnly | 100000   |     73.94 μs |   0.433 μs |   0.192 μs | 0.004 |    0.00 |         - |         - |        - |          - |        0.00 |
