```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.29 (8.0.29, 8.0.2926.32403), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=12  WarmupCount=8  

```
| Method                            | Mean     | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------------------------------- |---------:|----------:|----------:|------:|--------:|----------:|------------:|
| AuthorityFourWorkersFourMapActors | 1.992 ms | 0.1836 ms | 0.1434 ms |  0.25 |    0.02 |    2053 B |          NA |
| LegacySerialFourMapActors         | 8.046 ms | 0.3682 ms | 0.2875 ms |  1.00 |    0.05 |         - |          NA |
