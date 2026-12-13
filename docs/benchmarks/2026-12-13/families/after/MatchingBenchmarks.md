```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method        | Side  | Mean      | Error     | StdDev    | Gen0     | Gen1     | Gen2     | Allocated |
|-------------- |------ |----------:|----------:|----------:|---------:|---------:|---------:|----------:|
| GreedyMaximal | 50000 |  1.768 ms | 0.1881 ms | 0.0984 ms | 205.0781 | 169.9219 | 164.0625 |   2.54 MB |
| HopcroftKarp  | 50000 | 22.034 ms | 3.1435 ms | 1.6441 ms | 437.5000 | 375.0000 | 375.0000 |   8.09 MB |
