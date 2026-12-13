```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                     | Vertices | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|--------------------------- |--------- |----------:|----------:|----------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Build            | 100000   | 32.728 ms | 1.7758 ms | 0.7885 ms |  1.00 |    0.03 | 2857.1429 | 2142.8571 | 928.5714 |  25.61 MB |        1.00 |
| NetCodeGraph_Build         | 100000   | 14.323 ms | 1.2958 ms | 0.6777 ms |  0.44 |    0.02 | 4125.0000 | 1125.0000 | 968.7500 |  37.75 MB |        1.47 |
| NetCodeGraph_BuildPresized | 100000   | 11.739 ms | 1.5338 ms | 0.8022 ms |  0.36 |    0.02 | 3703.1250 |  656.2500 | 656.2500 |  32.21 MB |        1.26 |
| NetCodeGraph_ReserveOnly   | 100000   |  1.607 ms | 0.1088 ms | 0.0569 ms |  0.05 |    0.00 |  357.4219 |  357.4219 | 357.4219 |   13.9 MB |        0.54 |
