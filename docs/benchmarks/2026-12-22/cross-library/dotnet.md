```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method   | Dataset    | Mean        | Error      | StdDev     | Gen0      | Gen1     | Gen2     | Allocated  |
|--------- |----------- |------------:|-----------:|-----------:|----------:|---------:|---------:|-----------:|
| **Bfs**      | **GAP-road**   |   **532.74 ms** |  **16.852 ms** |   **8.814 ms** |         **-** |        **-** |        **-** |  **205.54 MB** |
| Dijkstra | GAP-road   | 2,567.10 ms |  48.048 ms |  21.334 ms |         - |        - |        - |  413.88 MB |
| Scc      | GAP-road   | 1,370.72 ms |  24.643 ms |  12.889 ms |         - |        - |        - |  753.65 MB |
| PageRank | GAP-road   | 2,611.98 ms |  25.668 ms |  11.397 ms |         - |        - |        - | 1591.32 MB |
| **Bfs**      | **Kron-21**    |   **149.68 ms** |   **9.508 ms** |   **4.973 ms** |         **-** |        **-** |        **-** |   **14.75 MB** |
| Dijkstra | Kron-21    | 1,814.86 ms | 362.254 ms | 189.466 ms |         - |        - |        - |  206.25 MB |
| Scc      | Kron-21    |   536.23 ms |  40.329 ms |  17.906 ms | 1000.0000 |        - |        - |  166.58 MB |
| PageRank | Kron-21    |   531.39 ms |  25.675 ms |  13.428 ms |         - |        - |        - |   392.6 MB |
| **Bfs**      | **roadNet-PA** |    **15.38 ms** |   **0.804 ms** |   **0.420 ms** |         **-** |        **-** |        **-** |    **9.34 MB** |
| Dijkstra | roadNet-PA |    74.57 ms |   0.885 ms |   0.463 ms |         - |        - |        - |   21.07 MB |
| Scc      | roadNet-PA |    50.86 ms |   2.430 ms |   1.271 ms |         - |        - |        - |   34.27 MB |
| PageRank | roadNet-PA |    64.41 ms |   2.570 ms |   1.344 ms |         - |        - |        - |   76.67 MB |
| **Bfs**      | **Urand-21**   |   **352.11 ms** |  **13.303 ms** |   **6.958 ms** |         **-** |        **-** |        **-** |      **18 MB** |
| Dijkstra | Urand-21   | 1,974.09 ms |  20.076 ms |   8.914 ms |         - |        - |        - |  516.54 MB |
| Scc      | Urand-21   | 1,118.04 ms |   9.435 ms |   4.935 ms |         - |        - |        - |      66 MB |
| PageRank | Urand-21   |   516.82 ms |  22.087 ms |  11.552 ms |         - |        - |        - |  384.51 MB |
| **Bfs**      | **web-Google** |    **13.82 ms** |   **0.251 ms** |   **0.131 ms** |         **-** |        **-** |        **-** |    **6.47 MB** |
| Dijkstra | web-Google |   102.74 ms |   1.072 ms |   0.476 ms |         - |        - |        - |    41.2 MB |
| Scc      | web-Google |    88.53 ms |   6.788 ms |   3.550 ms |  833.3333 | 666.6667 | 166.6667 |   72.37 MB |
| PageRank | web-Google |   122.64 ms |   0.885 ms |   0.463 ms |         - |        - |        - |   74.81 MB |
