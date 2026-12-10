```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=15  WarmupCount=10  

```
| Method                         | Mean       | Error      | StdDev     | Ratio  | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |-----------:|-----------:|-----------:|-------:|--------:|----------:|------------:|
| DirectBorrowedCallbackDispatch |   1.577 ns |  0.1539 ns |  0.1439 ns |   1.01 |    0.12 |         - |          NA |
| PooledQueuedWorkerRoundTrip    | 250.499 ns | 63.4757 ns | 59.3752 ns | 160.06 |   39.26 |         - |          NA |
