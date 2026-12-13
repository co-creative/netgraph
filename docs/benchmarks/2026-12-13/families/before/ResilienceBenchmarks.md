```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method                 | Vertices | Mean     | Error    | StdDev   | Gen0       | Gen1      | Allocated |
|----------------------- |--------- |---------:|---------:|---------:|-----------:|----------:|----------:|
| ConnectivityResilience | 40       | 144.5 ms | 21.48 ms | 11.23 ms | 47750.0000 | 6750.0000 | 287.16 MB |
