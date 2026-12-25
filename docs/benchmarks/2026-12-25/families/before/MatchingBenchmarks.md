```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method        | Side  | Mean      | Error     | StdDev    | Gen0      | Gen1      | Gen2      | Allocated |
|-------------- |------ |----------:|----------:|----------:|----------:|----------:|----------:|----------:|
| GreedyMaximal | 50000 |  2.542 ms | 0.0836 ms | 0.0437 ms |  542.9688 |  535.1563 |  535.1563 |   7.61 MB |
| HopcroftKarp  | 50000 | 44.762 ms | 1.3166 ms | 0.6886 ms | 1250.0000 | 1166.6667 | 1083.3333 |  38.95 MB |
