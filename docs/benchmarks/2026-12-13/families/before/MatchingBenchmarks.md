```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method        | Side  | Mean      | Error     | StdDev    | Gen0      | Gen1      | Gen2      | Allocated |
|-------------- |------ |----------:|----------:|----------:|----------:|----------:|----------:|----------:|
| GreedyMaximal | 50000 |  4.931 ms |  1.278 ms | 0.6684 ms |  664.0625 |  601.5625 |  585.9375 |   7.61 MB |
| HopcroftKarp  | 50000 | 96.232 ms | 10.116 ms | 5.2908 ms | 2833.3333 | 2000.0000 | 1000.0000 |  38.95 MB |
