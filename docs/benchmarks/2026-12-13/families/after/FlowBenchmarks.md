```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method      | Side | Mean     | Error     | StdDev    | Gen0     | Gen1     | Gen2     | Allocated |
|------------ |----- |---------:|----------:|----------:|---------:|---------:|---------:|----------:|
| EdmondsKarp | 100  | 1.836 ms | 0.1179 ms | 0.0616 ms | 642.5781 | 607.4219 | 597.6563 |    3.6 MB |
