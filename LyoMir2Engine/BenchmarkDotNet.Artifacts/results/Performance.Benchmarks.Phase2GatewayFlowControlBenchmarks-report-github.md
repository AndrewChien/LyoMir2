```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  MediumRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                               | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| LegacyUnboundedIngressRoundTrip      |  80.93 ns |  7.300 ns | 10.93 ns |  1.02 |    0.20 | 0.0334 |     280 B |        1.00 |
| BoundedPerConnectionIngressRoundTrip | 197.47 ns | 27.506 ns | 41.17 ns |  2.48 |    0.62 | 0.0334 |     280 B |        1.00 |
