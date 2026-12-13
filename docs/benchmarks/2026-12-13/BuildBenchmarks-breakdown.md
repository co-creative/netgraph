```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                         | Vertices | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|------------------------------- |--------- |----------:|----------:|----------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Build                | 100000   | 50.649 ms | 7.0055 ms | 3.1105 ms |  1.00 |    0.08 | 2833.3333 | 2166.6667 | 916.6667 |  25.61 MB |        1.00 |
| NetCodeGraph_Build             | 100000   | 12.395 ms | 1.0308 ms | 0.5391 ms |  0.25 |    0.02 | 4140.6250 | 1140.6250 | 984.3750 |  37.75 MB |        1.47 |
| NetCodeGraph_BuildPresized     | 100000   | 42.487 ms | 3.7928 ms | 1.6840 ms |  0.84 |    0.06 | 3687.5000 |  656.2500 | 656.2500 |  32.21 MB |        1.26 |
| NetCodeGraph_ReserveOnly       | 100000   |  1.351 ms | 0.1502 ms | 0.0785 ms |  0.03 |    0.00 |  388.6719 |  388.6719 | 388.6719 |   13.9 MB |        0.54 |
| NetCodeGraph_AddEdgeChecksOnly | 100000   |  3.164 ms | 0.0887 ms | 0.0464 ms |  0.06 |    0.00 | 3058.5938 |         - |        - |  18.31 MB |        0.71 |
