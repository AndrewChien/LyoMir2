```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=15  WarmupCount=10  

```
| Method                             | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|----------------------------------- |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| LegacyDescriptorBoundary           |  0.5559 ns | 0.0260 ns | 0.0244 ns |  1.00 |    0.06 |         - |          NA |
| SingleWriterLeaseBoundary          | 13.6112 ns | 1.7554 ns | 1.6420 ns | 24.53 |    3.05 |         - |          NA |
| SingleWriterLeaseWithSixteenGuards | 38.1960 ns | 3.8832 ns | 3.4423 ns | 68.84 |    6.66 |         - |          NA |
