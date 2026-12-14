```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method   | Dataset    | Mean      | Error     | StdDev    | Gen0      | Gen1      | Gen2      | Allocated |
|--------- |----------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|
| **Bfs**      | **roadNet-PA** |  **25.99 ms** |  **0.376 ms** |  **0.197 ms** |         **-** |         **-** |         **-** |   **9.34 MB** |
| Dijkstra | roadNet-PA | 265.35 ms | 70.919 ms | 37.092 ms |         - |         - |         - |  18.91 MB |
| Scc      | roadNet-PA |  61.78 ms |  1.724 ms |  0.902 ms |         - |         - |         - |  34.27 MB |
| PageRank | roadNet-PA | 291.79 ms |  4.736 ms |  2.477 ms |         - |         - |         - |   76.6 MB |
| **Bfs**      | **web-Google** |  **22.99 ms** |  **0.351 ms** |  **0.183 ms** |         **-** |         **-** |         **-** |   **6.47 MB** |
| Dijkstra | web-Google | 324.71 ms |  1.757 ms |  0.780 ms |         - |         - |         - |  23.02 MB |
| Scc      | web-Google | 164.34 ms |  5.612 ms |  2.935 ms | 6666.6667 | 3666.6667 | 1000.0000 |  72.38 MB |
| PageRank | web-Google | 410.65 ms |  3.286 ms |  1.718 ms |         - |         - |         - |  72.63 MB |
