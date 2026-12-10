```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  MediumRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                 | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| DirectSpanValueParser                  | 1.445 μs | 0.0092 μs | 0.0128 μs |  0.47 |    0.05 |      - |         - |        0.00 |
| LegacyClassHeaderAndPerPacketBodyArray | 3.133 μs | 0.2559 μs | 0.3670 μs |  1.01 |    0.16 | 2.8763 |   24064 B |        1.00 |
