```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| CompactArrayMessageRead    | 29.78 μs |  3.326 μs | 0.182 μs |  0.65 |    0.01 |         - |          NA |
| LegacyArrayListMessageRead | 45.84 μs | 18.338 μs | 1.005 μs |  1.00 |    0.03 |         - |          NA |
