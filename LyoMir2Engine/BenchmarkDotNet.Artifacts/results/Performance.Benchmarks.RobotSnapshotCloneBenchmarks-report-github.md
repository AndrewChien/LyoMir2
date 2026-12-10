```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  MediumRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------ |---------:|---------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| DirectLoopSnapshotClone | 14.81 μs | 1.084 μs | 1.622 μs |  0.82 |    0.12 | 11.1084 | 1.8463 |  90.76 KB |        0.97 |
| LegacyLinqSnapshotClone | 18.35 μs | 1.404 μs | 2.058 μs |  1.01 |    0.15 | 11.4136 | 1.8921 |  93.31 KB |        1.00 |
