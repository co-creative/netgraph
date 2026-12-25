```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method      | Side | Mean     | Error    | StdDev   | Gen0     | Gen1     | Gen2     | Allocated |
|------------ |----- |---------:|---------:|---------:|---------:|---------:|---------:|----------:|
| EdmondsKarp | 100  | 969.9 μs | 146.6 μs | 76.70 μs | 437.5000 | 433.5938 | 433.5938 |   3.59 MB |
