```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=12  WarmupCount=8  

```
| Method                            | Mean     | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------------------------------- |---------:|----------:|----------:|------:|--------:|----------:|------------:|
| AuthorityFourWorkersFourMapActors | 1.900 ms | 0.1576 ms | 0.1042 ms |  0.24 |    0.01 |    2050 B |          NA |
| LegacySerialFourMapActors         | 7.989 ms | 0.3310 ms | 0.2393 ms |  1.00 |    0.04 |         - |          NA |
