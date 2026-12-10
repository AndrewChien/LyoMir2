```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|------------------------ |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| SpanDecodePacket        |  52.69 μs | 116.57 μs | 6.390 μs |  0.32 |    0.03 | 13.6719 |    112 KB |        0.24 |
| LegacySliceDecodePacket | 163.58 μs |  83.79 μs | 4.593 μs |  1.00 |    0.03 | 57.6172 | 472.01 KB |        1.00 |
