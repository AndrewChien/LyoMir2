```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error        | StdDev      | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------- |-------------:|-------------:|------------:|------:|--------:|----------:|------------:|
| CachedEncodingRead   |     4.075 μs |     1.137 μs |   0.0623 μs | 0.004 |    0.00 |         - |          NA |
| LegacyEncodingLookup | 1,094.532 μs | 1,886.256 μs | 103.3920 μs | 1.006 |    0.12 |         - |          NA |
