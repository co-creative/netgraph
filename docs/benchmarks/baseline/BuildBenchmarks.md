```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method             | Vertices | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0      | Gen1      | Gen2      | Allocated | Alloc Ratio |
|------------------- |--------- |---------:|----------:|----------:|------:|--------:|----------:|----------:|----------:|----------:|------------:|
| QuikGraph_Build    | 100000   | 34.94 ms |  5.445 ms |  2.848 ms |  1.01 |    0.11 | 2781.2500 | 2031.2500 |  906.2500 |  25.61 MB |        1.00 |
| NetCodeGraph_Build | 100000   | 94.02 ms | 21.928 ms | 11.469 ms |  2.71 |    0.37 | 7000.0000 | 3166.6667 | 1500.0000 |  56.87 MB |        2.22 |
