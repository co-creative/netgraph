```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method   | Dataset    | Mean        | Error      | StdDev     | Gen0      | Gen1     | Gen2     | Allocated  |
|--------- |----------- |------------:|-----------:|-----------:|----------:|---------:|---------:|-----------:|
| **Bfs**      | **GAP-road**   |   **517.52 ms** |   **1.797 ms** |   **0.798 ms** |         **-** |        **-** |        **-** |  **205.54 MB** |
| Dijkstra | GAP-road   | 2,479.80 ms |   9.280 ms |   4.120 ms |         - |        - |        - |  413.87 MB |
| Scc      | GAP-road   | 1,317.15 ms |   4.437 ms |   1.582 ms |         - |        - |        - |  753.65 MB |
| PageRank | GAP-road   | 2,548.41 ms |  11.975 ms |   6.263 ms |         - |        - |        - | 1682.68 MB |
| **Bfs**      | **Kron-21**    |   **153.31 ms** |   **7.171 ms** |   **3.750 ms** |         **-** |        **-** |        **-** |   **14.75 MB** |
| Dijkstra | Kron-21    | 1,549.33 ms | 239.542 ms | 125.285 ms |         - |        - |        - |  206.26 MB |
| Scc      | Kron-21    |   517.68 ms |   8.330 ms |   3.699 ms | 1000.0000 |        - |        - |  166.58 MB |
| PageRank | Kron-21    |   320.42 ms |  16.377 ms |   8.565 ms |         - |        - |        - |  480.61 MB |
| **Bfs**      | **roadNet-PA** |    **15.78 ms** |   **0.272 ms** |   **0.142 ms** |         **-** |        **-** |        **-** |    **9.34 MB** |
| Dijkstra | roadNet-PA |    71.08 ms |   0.514 ms |   0.269 ms |         - |        - |        - |   21.07 MB |
| Scc      | roadNet-PA |    47.87 ms |   0.281 ms |   0.147 ms |         - |        - |        - |   34.27 MB |
| PageRank | roadNet-PA |    53.40 ms |   1.076 ms |   0.563 ms |  200.0000 | 200.0000 | 200.0000 |   80.84 MB |
| **Bfs**      | **Urand-21**   |   **351.89 ms** |   **5.121 ms** |   **2.274 ms** |         **-** |        **-** |        **-** |      **18 MB** |
| Dijkstra | Urand-21   | 1,872.81 ms |   9.949 ms |   4.418 ms |         - |        - |        - |  516.54 MB |
| Scc      | Urand-21   | 1,104.22 ms |  11.293 ms |   5.907 ms |         - |        - |        - |      66 MB |
| PageRank | Urand-21   |   368.48 ms |  17.534 ms |   9.171 ms |         - |        - |        - |  472.52 MB |
| **Bfs**      | **web-Google** |    **12.14 ms** |   **0.130 ms** |   **0.068 ms** |         **-** |        **-** |        **-** |    **6.47 MB** |
| Dijkstra | web-Google |    97.87 ms |   0.506 ms |   0.225 ms |         - |        - |        - |    41.2 MB |
| Scc      | web-Google |    85.48 ms |   5.014 ms |   2.622 ms |  833.3333 | 666.6667 | 166.6667 |   72.37 MB |
| PageRank | web-Google |   117.79 ms |   2.196 ms |   1.149 ms |         - |        - |        - |   88.18 MB |
