```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method            | Vertices | Mean     | Error    | StdDev  | Gen0      | Gen1      | Gen2     | Allocated |
|------------------ |--------- |---------:|---------:|--------:|----------:|----------:|---------:|----------:|
| EulerianTraversal | 100000   | 283.0 ms | 18.38 ms | 9.61 ms | 3000.0000 | 1500.0000 | 500.0000 |   66.4 MB |
