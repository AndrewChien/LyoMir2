```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=15  WarmupCount=10  

```
| Method                      | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| LegacyMaximumWorkerLoadOnly |   179.6 ns |  41.38 ns |  38.70 ns |  1.05 |    0.34 |      - |         - |          NA |
| EvaluateBalancedWindow      | 4,025.3 ns | 925.67 ns | 865.88 ns | 23.59 |    7.72 | 0.5646 |    4744 B |          NA |
| EvaluateSkewedWindow        | 4,111.7 ns | 938.12 ns | 877.51 ns | 24.10 |    7.85 | 0.5646 |    4744 B |          NA |
