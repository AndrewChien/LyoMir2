```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean        | Error        | StdDev       | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------------------------- |------------:|-------------:|-------------:|------:|--------:|----------:|------------:|
| FrozenMetadataQueries       |    20.25 μs |     49.76 μs |     2.727 μs | 0.003 |    0.00 |         - |          NA |
| LegacyLinearMetadataQueries | 6,719.23 μs | 25,228.43 μs | 1,382.856 μs | 1.029 |    0.26 |         - |          NA |
