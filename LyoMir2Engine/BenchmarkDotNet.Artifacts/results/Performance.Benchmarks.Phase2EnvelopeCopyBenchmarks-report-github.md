```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| DirectProductionEnvelope  |  39.06 ns | 198.33 ns | 10.871 ns |  0.11 |    0.03 | 0.0382 |      - |     320 B |        0.15 |
| LegacyStreamAndFinalArray | 355.59 ns |  84.43 ns |  4.628 ns |  1.00 |    0.02 | 0.2503 | 0.0005 |    2096 B |        1.00 |
