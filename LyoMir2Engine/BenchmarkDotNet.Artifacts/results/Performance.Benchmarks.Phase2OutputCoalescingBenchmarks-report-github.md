```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  MediumRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| CoalescedInFixedOutputSlot            | 232.7 ns |  5.72 ns |  8.20 ns |  0.78 |    0.07 |      - |         - |        0.00 |
| LegacyRejectedThenSynchronousFallback | 302.1 ns | 19.29 ns | 27.04 ns |  1.01 |    0.12 | 0.0105 |      88 B |        1.00 |
