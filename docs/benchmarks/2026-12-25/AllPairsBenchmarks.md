```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD Ryzen 9 9900X3D 4.40GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method        | Vertices | Parallel | Mean         | Error      | StdDev     |
|-------------- |--------- |--------- |-------------:|-----------:|-----------:|
| **FloydWarshall** | **32**       | **False**    |     **20.15 μs** |   **0.549 μs** |   **0.287 μs** |
| Johnson       | 32       | False    |     18.28 μs |   0.232 μs |   0.122 μs |
| **FloydWarshall** | **32**       | **True**     |    **295.21 μs** |   **5.821 μs** |   **3.045 μs** |
| Johnson       | 32       | True     |     17.20 μs |   0.358 μs |   0.187 μs |
| **FloydWarshall** | **64**       | **False**    |    **150.07 μs** |   **5.785 μs** |   **3.026 μs** |
| Johnson       | 64       | False    |    161.12 μs |   8.317 μs |   4.350 μs |
| **FloydWarshall** | **64**       | **True**     |    **815.42 μs** |  **35.955 μs** |  **18.805 μs** |
| Johnson       | 64       | True     |     48.50 μs |   1.561 μs |   0.816 μs |
| **FloydWarshall** | **128**      | **False**    |  **1,485.58 μs** |  **65.415 μs** |  **29.045 μs** |
| Johnson       | 128      | False    |  1,224.26 μs |  88.803 μs |  46.446 μs |
| **FloydWarshall** | **128**      | **True**     |  **1,849.37 μs** |  **27.714 μs** |  **14.495 μs** |
| Johnson       | 128      | True     |    345.12 μs |  72.931 μs |  38.144 μs |
| **FloydWarshall** | **256**      | **False**    | **14,776.85 μs** | **284.879 μs** | **148.997 μs** |
| Johnson       | 256      | False    |  6,119.30 μs | 245.569 μs | 128.437 μs |
| **FloydWarshall** | **256**      | **True**     |  **5,300.81 μs** | **124.972 μs** |  **65.363 μs** |
| Johnson       | 256      | True     |  1,336.56 μs | 149.534 μs |  78.209 μs |
