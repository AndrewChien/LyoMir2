```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                            | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| LegacyLogicalFrameParse           |  9.912 ns |  3.188 ns | 0.1748 ns |  1.00 |    0.02 | 0.0057 |      48 B |        1.00 |
| LengthPrefixedTransportFrameParse | 14.270 ns | 11.311 ns | 0.6200 ns |  1.44 |    0.06 | 0.0057 |      48 B |        1.00 |
