```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method        | Side  | Mean        | Error     | StdDev   | Gen0     | Gen1     | Gen2     | Allocated |
|-------------- |------ |------------:|----------:|---------:|---------:|---------:|---------:|----------:|
| GreedyMaximal | 50000 |    546.4 μs |   8.30 μs |  4.34 μs | 157.2266 | 152.3438 | 152.3438 |   2.54 MB |
| HopcroftKarp  | 50000 | 11,016.3 μs | 122.00 μs | 63.81 μs | 625.0000 | 625.0000 | 625.0000 |   9.78 MB |
