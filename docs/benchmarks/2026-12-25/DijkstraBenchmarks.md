```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                | Vertices | Mean      | Error     | StdDev    | Ratio | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|---------------------- |--------- |----------:|----------:|----------:|------:|---------:|---------:|---------:|----------:|------------:|
| QuikGraph_Dijkstra    | 100000   | 98.964 ms | 1.8131 ms | 0.9483 ms |  1.00 | 833.3333 | 666.6667 | 500.0000 |   39.1 MB |        1.00 |
| NetCodeGraph_Dijkstra | 100000   |  9.147 ms | 0.1258 ms | 0.0658 ms |  0.09 | 234.3750 | 218.7500 | 218.7500 |   8.01 MB |        0.20 |
