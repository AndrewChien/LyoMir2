```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=12  WarmupCount=8  

```
| Method                            | Mean     | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------------------------------- |---------:|----------:|----------:|------:|--------:|----------:|------------:|
| AuthorityFourWorkersFourMapActors | 2.128 ms | 0.4405 ms | 0.3439 ms |  0.28 |    0.04 |    2042 B |          NA |
| LegacySerialFourMapActors         | 7.607 ms | 0.3708 ms | 0.2895 ms |  1.00 |    0.05 |         - |          NA |
