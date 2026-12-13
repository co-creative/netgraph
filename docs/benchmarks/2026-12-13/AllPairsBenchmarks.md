```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core Ultra 7 268V 2.20GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.101
  [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=8  WarmupCount=3  

```
| Method        | Vertices | Parallel | Mean         | Error      | StdDev     |
|-------------- |--------- |--------- |-------------:|-----------:|-----------:|
| **FloydWarshall** | **32**       | **False**    |     **37.02 μs** |   **2.880 μs** |   **1.506 μs** |
| Johnson       | 32       | False    |     29.61 μs |   1.364 μs |   0.606 μs |
| **FloydWarshall** | **32**       | **True**     |    **183.10 μs** |   **2.092 μs** |   **1.094 μs** |
| Johnson       | 32       | True     |     25.77 μs |   0.755 μs |   0.395 μs |
| **FloydWarshall** | **64**       | **False**    |    **311.48 μs** |  **20.763 μs** |  **10.859 μs** |
| Johnson       | 64       | False    |    384.73 μs |   6.915 μs |   3.617 μs |
| **FloydWarshall** | **64**       | **True**     |    **566.55 μs** |   **4.635 μs** |   **2.424 μs** |
| Johnson       | 64       | True     |    139.26 μs |  10.056 μs |   5.259 μs |
| **FloydWarshall** | **128**      | **False**    |  **2,556.97 μs** | **175.046 μs** |  **91.553 μs** |
| Johnson       | 128      | False    |  2,187.84 μs | 134.085 μs |  70.129 μs |
| **FloydWarshall** | **128**      | **True**     |  **2,085.68 μs** |  **86.495 μs** |  **45.238 μs** |
| Johnson       | 128      | True     |    584.99 μs |  39.552 μs |  20.687 μs |
| **FloydWarshall** | **256**      | **False**    | **18,123.19 μs** | **282.076 μs** | **125.243 μs** |
| Johnson       | 256      | False    |  9,940.31 μs | 594.647 μs | 311.012 μs |
| **FloydWarshall** | **256**      | **True**     |  **8,045.39 μs** | **419.609 μs** | **219.464 μs** |
| Johnson       | 256      | True     |  2,283.51 μs | 104.513 μs |  54.662 μs |
