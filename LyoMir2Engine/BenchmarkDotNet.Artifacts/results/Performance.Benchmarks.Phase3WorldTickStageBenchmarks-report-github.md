```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=15  WarmupCount=10  

```
| Method                                    | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| LegacyOwnerStageTelemetry                 |   414.9 ns |  59.98 ns |  56.11 ns |  1.02 |    0.19 |         - |          NA |
| SystemStageTelemetryWithCumulativeBudgets | 1,263.0 ns | 149.09 ns | 139.46 ns |  3.09 |    0.52 |         - |          NA |
| LegacyPlusSystemStageTelemetry            | 1,275.2 ns | 110.96 ns | 103.79 ns |  3.12 |    0.47 |         - |          NA |
