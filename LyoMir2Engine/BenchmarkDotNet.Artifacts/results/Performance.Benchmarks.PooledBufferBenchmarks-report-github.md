```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|------------------------------- |----------:|-----------:|----------:|------:|--------:|--------:|----------:|------------:|
| PooledTemporaryBuffers         |  2.039 μs |  0.1537 μs | 0.0084 μs |  0.13 |    0.02 |       - |         - |        0.00 |
| LegacyAllocateTemporaryBuffers | 15.692 μs | 39.2001 μs | 2.1487 μs |  1.01 |    0.18 | 15.7471 |  131840 B |        1.00 |
