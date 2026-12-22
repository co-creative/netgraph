```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method           | Vertices | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated   | Alloc Ratio |
|----------------- |--------- |----------:|----------:|----------:|------:|--------:|---------:|---------:|---------:|------------:|------------:|
| QuikGraph_Bfs    | 100000   | 12.981 ms | 0.4977 ms | 0.2603 ms |  1.00 |    0.03 | 328.1250 | 234.3750 | 234.3750 | 11098.09 KB |        1.00 |
| NetCodeGraph_Bfs | 100000   |  1.002 ms | 0.0149 ms | 0.0066 ms |  0.08 |    0.00 |  31.2500 |  31.2500 |  31.2500 |    879.4 KB |        0.08 |
| QuikGraph_Dfs    | 100000   | 12.623 ms | 0.1553 ms | 0.0554 ms |  0.97 |    0.02 | 468.7500 | 421.8750 | 375.0000 | 14682.88 KB |        1.32 |
| NetCodeGraph_Dfs | 100000   |  1.203 ms | 0.0129 ms | 0.0057 ms |  0.09 |    0.00 |  52.7344 |  52.7344 |  52.7344 |     1661 KB |        0.15 |
