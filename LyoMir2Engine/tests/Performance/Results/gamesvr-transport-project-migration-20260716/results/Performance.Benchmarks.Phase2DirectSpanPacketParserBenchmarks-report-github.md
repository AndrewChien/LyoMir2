```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  MediumRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2
WarmupCount=10

```
| Method                                 | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| DirectSpanValueParser                  | 1.952 μs | 0.1262 μs | 0.1889 μs |  0.37 |    0.06 |      - |         - |        0.00 |
| LegacyClassHeaderAndPerPacketBodyArray | 5.395 μs | 0.4072 μs | 0.6095 μs |  1.01 |    0.16 | 2.8763 |   24064 B |        1.00 |
