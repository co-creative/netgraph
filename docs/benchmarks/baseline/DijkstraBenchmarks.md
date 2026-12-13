```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                | Vertices | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|---------------------- |--------- |----------:|----------:|---------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Dijkstra    | 100000   | 252.87 ms | 18.409 ms | 9.628 ms |  1.00 |    0.05 | 3000.0000 | 1333.3333 | 333.3333 |   39.1 MB |        1.00 |
| NetCodeGraph_Dijkstra | 100000   |  58.45 ms |  3.375 ms | 1.765 ms |  0.23 |    0.01 | 1500.0000 |  750.0000 | 625.0000 |  26.01 MB |        0.67 |
