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
| LegacyUnboundedIngressRoundTrip      |  81.13 ns |  7.020 ns | 10.51 ns |  1.02 |    0.19 | 0.0334 |     280 B |        1.00 |
| BoundedPerConnectionIngressRoundTrip | 197.55 ns | 26.612 ns | 39.83 ns |  2.48 |    0.59 | 0.0334 |     280 B |        1.00 |
