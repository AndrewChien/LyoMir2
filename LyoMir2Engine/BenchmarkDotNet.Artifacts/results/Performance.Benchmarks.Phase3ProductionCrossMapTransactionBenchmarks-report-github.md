```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=12  WarmupCount=8  

```
| Method                     | Mean        | Error       | StdDev      | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |------------:|------------:|------------:|-------:|--------:|-------:|----------:|------------:|
| LegacyDeleteRouteAdd       |    151.1 ns |    25.13 ns |    18.17 ns |   1.01 |    0.17 | 0.0143 |     120 B |        1.00 |
| FiveStageWorkerTransaction | 44,556.6 ns | 4,333.53 ns | 2,866.36 ns | 298.83 |   39.30 | 0.6104 |    5155 B |       42.96 |
