```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                | Vertices | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0      | Gen1      | Gen2     | Allocated | Alloc Ratio |
|---------------------- |--------- |----------:|---------:|---------:|------:|--------:|----------:|----------:|---------:|----------:|------------:|
| QuikGraph_Dijkstra    | 100000   | 176.77 ms | 4.928 ms | 2.577 ms |  1.00 |    0.02 | 3000.0000 | 1333.3333 | 333.3333 |   39.1 MB |        1.00 |
| NetCodeGraph_Dijkstra | 100000   |  21.71 ms | 0.525 ms | 0.274 ms |  0.12 |    0.00 |   62.5000 |   62.5000 |  62.5000 |    3.7 MB |        0.09 |
