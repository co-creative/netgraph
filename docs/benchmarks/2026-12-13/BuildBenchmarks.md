```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method             | Vertices | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|------------------- |--------- |---------:|---------:|---------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Build    | 100000   | 30.98 ms | 1.105 ms | 0.491 ms |  1.00 |    0.02 | 2866.6667 | 2133.3333 | 933.3333 |  25.61 MB |        1.00 |
| NetCodeGraph_Build | 100000   | 16.79 ms | 0.896 ms | 0.320 ms |  0.54 |    0.01 | 4125.0000 | 1125.0000 | 968.7500 |  37.75 MB |        1.47 |
