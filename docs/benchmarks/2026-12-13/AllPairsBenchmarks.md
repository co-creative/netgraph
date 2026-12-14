```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method        | Vertices | Parallel | Mean         | Error      | StdDev     |
|-------------- |--------- |--------- |-------------:|-----------:|-----------:|
| **FloydWarshall** | **32**       | **False**    |     **34.50 μs** |   **2.035 μs** |   **1.065 μs** |
| Johnson       | 32       | False    |     30.13 μs |   1.159 μs |   0.514 μs |
| **FloydWarshall** | **32**       | **True**     |    **181.35 μs** |   **2.609 μs** |   **1.158 μs** |
| Johnson       | 32       | True     |     24.77 μs |   1.587 μs |   0.705 μs |
| **FloydWarshall** | **64**       | **False**    |    **307.89 μs** |  **15.498 μs** |   **8.106 μs** |
| Johnson       | 64       | False    |    404.03 μs |   9.825 μs |   5.139 μs |
| **FloydWarshall** | **64**       | **True**     |    **559.84 μs** |   **5.886 μs** |   **3.079 μs** |
| Johnson       | 64       | True     |    125.83 μs |  13.892 μs |   7.266 μs |
| **FloydWarshall** | **128**      | **False**    |  **2,432.31 μs** |   **8.072 μs** |   **4.222 μs** |
| Johnson       | 128      | False    |  2,199.18 μs |  96.544 μs |  50.494 μs |
| **FloydWarshall** | **128**      | **True**     |  **2,049.06 μs** |  **44.979 μs** |  **19.971 μs** |
| Johnson       | 128      | True     |    575.19 μs |  29.040 μs |  15.189 μs |
| **FloydWarshall** | **256**      | **False**    | **17,374.80 μs** | **676.410 μs** | **353.775 μs** |
| Johnson       | 256      | False    |  9,012.74 μs |  21.871 μs |  11.439 μs |
| **FloydWarshall** | **256**      | **True**     |  **7,970.46 μs** | **194.937 μs** |  **86.553 μs** |
| Johnson       | 256      | True     |  2,360.06 μs |  95.519 μs |  49.958 μs |
